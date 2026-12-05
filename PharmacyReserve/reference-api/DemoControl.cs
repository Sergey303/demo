using System.Globalization;
using System.Text.Json;

public sealed class DemoControl(Database db, bool test)
{
    public bool Test { get; } = test;
    public bool WorkersEnabled { get; private set; } = !test;
    public SemaphoreSlim WorkerGate { get; } = new(1, 1);
    readonly object publicGate = new();
    int publicRequests;
    bool resetting;

    public bool EnterPublic()
    {
        lock (publicGate)
        {
            if (resetting) return false;
            publicRequests++;
            return true;
        }
    }
    public void ExitPublic()
    {
        lock (publicGate) publicRequests--;
    }

    public async Task<DateTimeOffset> Now(Sql sql)
    {
        if (!Test)
        {
            var utc = DateTimeOffset.UtcNow;
            return DateTimeOffset.FromUnixTimeMilliseconds(utc.ToUnixTimeMilliseconds());
        }
        return (await sql.Read("SELECT clock FROM test_control WHERE singleton", r => Sql.Utc(r, 0))).Single();
    }

    public async Task<string> Adapter(Sql sql) => !Test ? "READY" :
        (await sql.Read("SELECT adapter FROM test_control WHERE singleton", r => r.GetString(0))).Single();

    public async Task Trigger(string point, Guid id)
    {
        if (!Test) return;
        await using var conn = await db.Open();
        await using var sql = new Sql(conn);
        var modes = await sql.Read("""
            UPDATE test_control SET hit=true
            WHERE singleton AND NOT hit AND point=@point AND (aggregate_id IS NULL OR aggregate_id=@id)
            RETURNING mode
            """, r => r.GetString(0), ("point", point), ("id", id));
        if (modes.SingleOrDefault() == "CRASH") Environment.Exit(97);
        if (modes.Count != 0) throw new DropResponseException();
    }

    static InputError Conflict() => new(409, "CONTROL_CONFLICT");
    public async Task<object> Execute(string operation, JsonElement input, Reservations reservations)
    {
        if (operation is "reset" or "workers" or "tick")
        {
            await WorkerGate.WaitAsync();
            try
            {
                switch (operation)
                {
                    case "workers":
                        Protocol.Exact(input, "enabled");
                        var enabled = input.GetProperty("enabled");
                        if (enabled.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) throw Protocol.Invalid();
                        WorkersEnabled = enabled.GetBoolean();
                        return new { };
                    case "tick":
                        Protocol.Exact(input, "worker");
                        var worker = Protocol.Text(input.GetProperty("worker"));
                        if (worker is "outbox" or "reconcile") throw Conflict();
                        if (worker is not ("expiry" or "pending")) throw Protocol.Invalid();
                        if (WorkersEnabled) throw Conflict();
                        return new { attempted = await reservations.Tick(worker, manual: true) };
                    default:
                        Protocol.Exact(input);
                        lock (publicGate)
                        {
                            if (WorkersEnabled || publicRequests != 0) throw Conflict();
                            resetting = true;
                        }
                        try
                        {
                            await using var conn = await db.Open();
                            await using var sql = new Sql(conn, await conn.BeginTransactionAsync());
                            await sql.Exec("""
                                TRUNCATE audit,pending_job,processed_event,idempotency_record,allocation,reservation_line,
                                    reservation,stock,pharmacy,product,test_control
                                """);
                            await sql.Exec(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory,"sql","002_fixture.sql")));
                            await sql.Commit();
                            return new { };
                        }
                        finally { lock (publicGate) resetting = false; }
                }
            }
            finally { WorkerGate.Release(); }
        }

        await using var connection = await db.Open();
        await using var dbCommand = new Sql(connection);
        switch (operation)
        {
            case "fault-get":
                return (await dbCommand.Read("SELECT point,hit FROM test_control WHERE singleton",
                    r => new { point = r.IsDBNull(0) ? null : r.GetString(0), hit = r.GetBoolean(1) })).Single();
            case "clock":
                Protocol.Exact(input, "now");
                string stamp = Protocol.Text(input.GetProperty("now"));
                if (!DateTimeOffset.TryParseExact(stamp, "yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal, out var now)) throw Protocol.Invalid();
                if (await dbCommand.Exec("UPDATE test_control SET clock=@now WHERE singleton AND clock<=@now",
                        ("now", now.ToUniversalTime())) != 1) throw Conflict();
                break;
            case "adapter":
                Protocol.Exact(input, "mode");
                string adapter = Protocol.Text(input.GetProperty("mode"));
                if (adapter is not ("READY" or "UNKNOWN" or "UNAVAILABLE")) throw Protocol.Invalid();
                await dbCommand.Exec("UPDATE test_control SET adapter=@mode WHERE singleton", ("mode", adapter));
                break;
            case "stock":
                Protocol.Exact(input, "pharmacyId", "productId", "onHand", "unitPrice");
                string pharmacy = Protocol.Text(input.GetProperty("pharmacyId"));
                string product = Protocol.Text(input.GetProperty("productId"));
                int onHand = Protocol.Number(input.GetProperty("onHand"), 0, 1000000);
                string priceString = Protocol.Text(input.GetProperty("unitPrice"));
                if (!Protocol.Identifier(pharmacy) || !Protocol.Identifier(product) ||
                    !System.Text.RegularExpressions.Regex.IsMatch(priceString, @"\A(0|[1-9][0-9]{0,9})\.[0-9]{2}\z") ||
                    !decimal.TryParse(priceString, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price))
                    throw Protocol.Invalid();
                if (await dbCommand.Exec("""
                    UPDATE stock SET on_hand=@onHand,unit_price=@price,version=version+1
                    WHERE pharmacy_id=@pharmacy AND product_id=@product AND held<=@onHand
                    """, ("onHand", onHand), ("price", price), ("pharmacy", pharmacy), ("product", product)) != 1) throw Conflict();
                break;
            case "fault":
                Protocol.Exact(input, "point", "mode", "aggregateId");
                string point = Protocol.Text(input.GetProperty("point"));
                string mode = Protocol.Text(input.GetProperty("mode"));
                var aggregate = input.GetProperty("aggregateId");
                Guid? id = null;
                if (aggregate.ValueKind != JsonValueKind.Null)
                {
                    if (!Protocol.Uuid(Protocol.Text(aggregate), out var parsed)) throw Protocol.Invalid();
                    id = parsed;
                }
                if (point.StartsWith("R_", StringComparison.Ordinal) || point.StartsWith("I_", StringComparison.Ordinal))
                    throw Conflict();
                if (point is not ("P0_BEFORE_COMMIT" or "P0_AFTER_COMMIT") ||
                    mode is not ("CRASH" or "DROP_RESPONSE")) throw Protocol.Invalid();
                if (point == "P0_BEFORE_COMMIT" && mode == "DROP_RESPONSE") throw Conflict();
                await dbCommand.Exec("""
                    UPDATE test_control SET point=@point,mode=@mode,aggregate_id=CAST(@id AS uuid),hit=false WHERE singleton
                    """, ("point", point), ("mode", mode), ("id", id?.ToString()));
                break;
            case "link": throw Conflict();
            default: throw new InputError(404, "NOT_FOUND");
        }
        return new { };
    }
}

public sealed class Worker(Reservations service, DemoControl control, ILogger<Worker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await control.WorkerGate.WaitAsync(stoppingToken);
            try
            {
                if (control.WorkersEnabled)
                {
                    await RunPass("pending");
                    await RunPass("expiry");
                }
            }
            finally { control.WorkerGate.Release(); }
        }
    }

    async Task RunPass(string worker)
    {
        try { await service.Tick(worker, manual: false); }
        catch (Exception error)
        {
            log.LogWarning("Worker {Worker} pass interrupted ({ErrorType})", worker, error.GetType().Name);
        }
    }
}
