using System.Data;
using System.Text.Json;

public sealed class Reservations(Database db, DemoControl control, int ttlSeconds)
{
    sealed record Stock(int OnHand, int Held, decimal UnitPrice);
    sealed record Replay(string Payload, Reply Reply);
    sealed record Issued(Guid Id, string Principal, int Version, string Body, Guid Correlation);

    public async Task<Reply> Availability(string pharmacy, string product, Guid correlation)
    {
        await using var connection = await db.Open();
        await using var sql = new Sql(connection, await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead));
        if (!await Known(sql, "pharmacy", pharmacy) || !await Known(sql, "product", product))
            return Reply.Error(404, "NOT_FOUND", correlation);
        var values = await sql.Read("SELECT on_hand-held FROM stock WHERE pharmacy_id=@p AND product_id=@q",
            r => r.GetInt32(0), ("p", pharmacy), ("q", product));
        return Reply.Json(200, new { pharmacyId = pharmacy, productId = product,
            available = values.SingleOrDefault(), asOf = Protocol.Stamp(await control.Now(sql)) }, correlation);
    }

    public async Task<Reply> Get(Guid id, Principal actor, Guid correlation)
    {
        await using var connection = await db.Open();
        await using var sql = new Sql(connection, await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead));
        var current = await Load(sql, id, locked: false, actor);
        if (current is null) return Reply.Error(404, "NOT_FOUND", correlation);
        return Reply.Json(200, current.Effective(await control.Now(sql)), correlation);
    }

    public async Task<Reply> Create(CreateRequest request, Principal actor, string key, Guid correlation)
    {
        await using var connection = await db.Open();
        await using var sql = new Sql(connection, await connection.BeginTransactionAsync());
        // Namespace 1 of the two-int advisory key space is reserved for create serialization.
        await sql.Exec("SELECT pg_advisory_xact_lock(1,hashtext(@key))", ("key", $"{actor.Id}:{key}"));
        string payload = JsonSerializer.Serialize(request, Protocol.Json);
        var replays = await sql.Read("""
            SELECT payload,http_status,response,correlation_id,location
            FROM idempotency_record WHERE principal=@principal AND key=@key
            """, r => new Replay(r.GetString(0), new(r.GetInt32(1), r.GetString(2), r.GetGuid(3), r.GetString(4))),
            ("principal", actor.Id), ("key", key));
        if (replays.Count > 0)
            return replays[0].Payload == payload ? replays[0].Reply : Reply.Error(409, "IDEMPOTENCY_MISMATCH", correlation);
        if (!await Known(sql, "pharmacy", request.PharmacyId))
            return Reply.Error(404, "NOT_FOUND", correlation);
        foreach (var line in request.Lines)
            if (!await Known(sql, "product", line.ProductId)) return Reply.Error(404, "NOT_FOUND", correlation);
        string mode = await control.Adapter(sql);
        if (mode == "UNAVAILABLE") return Reply.Error(503, "SERVICE_UNAVAILABLE", correlation);

        Guid id = Guid.NewGuid();
        DateTimeOffset created = await control.Now(sql);
        var lines = request.Lines.Select(x => new ReservationLine(x.ProductId, x.Qty, null)).ToArray();
        var reservation = new Reservation(id, request.PharmacyId, "PENDING", lines, Protocol.Stamp(created),
            null, null, null, 1);
        // The initial row and lines become visible only with the transaction's final outcome.
        await sql.Exec("""
            INSERT INTO reservation(id,principal,pharmacy_id,status,created_at,version)
            VALUES (@id,@principal,@pharmacy,'PENDING',@created,1)
            """, ("id", id), ("principal", actor.Id), ("pharmacy", request.PharmacyId), ("created", created));
        foreach (var line in lines)
            await sql.Exec("INSERT INTO reservation_line(reservation_id,product_id,qty) VALUES (@id,@product,@qty)",
                ("id", id), ("product", line.ProductId), ("qty", line.Qty));

        if (mode == "UNKNOWN")
            await sql.Exec("INSERT INTO pending_job(reservation_id,correlation_id) VALUES (@id,@correlation)",
                ("id", id), ("correlation", correlation));
        else
            reservation = await Allocate(sql, reservation, initial: true);

        string location = $"/reservations/{id}";
        Reply reply = reservation.Status switch
        {
            "CONFIRMED" => Reply.Json(201, reservation, correlation, location),
            "REJECTED" => Reply.Error(409, "INSUFFICIENT_STOCK", correlation, id),
            _ => Reply.Json(202, reservation, correlation, location)
        };
        await sql.Exec("""
            INSERT INTO idempotency_record(principal,key,reservation_id,payload,http_status,response,location,correlation_id)
            VALUES (@principal,@key,@id,@payload,@status,@body,@location,@correlation)
            """, ("principal", actor.Id), ("key", key), ("id", id), ("payload", payload),
            ("status", reply.Status), ("body", reply.Body), ("location", location), ("correlation", correlation));
        await Audit(sql, id, correlation, Guid.NewGuid(), reservation.Status);
        await Commit(sql, id);
        return reply;
    }

    public async Task<Reply> Act(Guid id, Principal actor, Guid correlation, CollectRequest? collect)
    {
        await using var connection = await db.Open();
        await using var sql = new Sql(connection, await connection.BeginTransactionAsync());
        var current = await Load(sql, id, locked: true, actor);
        if (current is null) return Reply.Error(404, "NOT_FOUND", correlation);
        if (collect is not null)
        {
            await sql.Exec("SELECT pg_advisory_xact_lock(2,hashtext(@event))", ("event", collect.EventId.ToString()));
            var events = await sql.Read("""
                SELECT reservation_id,principal,expected_version,response,correlation_id
                FROM processed_event WHERE event_id=@event
                """, r => new Issued(r.GetGuid(0), r.GetString(1), r.GetInt32(2), r.GetString(3), r.GetGuid(4)),
                ("event", collect.EventId));
            if (events.Count != 0)
            {
                var old = events[0];
                return (old.Id, old.Principal, old.Version) == (id, actor.Id, collect.ExpectedVersion)
                    ? new Reply(200, old.Body, old.Correlation) : Reply.Error(409, "EVENT_MISMATCH", correlation);
            }
        }

        var now = await control.Now(sql);
        var effective = current.Effective(now);
        if (collect is null && effective.Status == "CANCELLED") return Reply.Json(200, effective, correlation);
        if (effective.Status != "CONFIRMED")
            return Reply.Error(409, effective.Status == "EXPIRED" ? "RESERVATION_EXPIRED" : "STATE_CONFLICT", correlation);
        if (collect is not null && collect.ExpectedVersion != current.Version)
            return Reply.Error(409, "STALE_VERSION", correlation);

        var settled = await Settle(sql, current, collect is null ? "CANCELLED" : "COLLECTED", now);
        Reply reply = Reply.Json(200, settled, correlation);
        Guid eventId = collect?.EventId ?? Guid.NewGuid();
        if (collect is not null)
            await sql.Exec("""
                INSERT INTO processed_event(event_id,reservation_id,principal,expected_version,response,correlation_id)
                VALUES (@event,@id,@principal,@version,@body,@correlation)
                """, ("event", eventId), ("id", id), ("principal", actor.Id), ("version", collect.ExpectedVersion),
                ("body", reply.Body), ("correlation", correlation));
        await Audit(sql, id, correlation, eventId, settled.Status);
        await Commit(sql, id);
        return reply;
    }

    public async Task<int> Tick(string worker, bool manual)
    {
        await using var scanConnection = await db.Open();
        await using var scan = new Sql(scanConnection);
        List<Guid> ids;
        if (worker == "expiry")
            ids = await scan.Read("""
                SELECT id FROM reservation WHERE status='CONFIRMED' AND expires_at<=@now ORDER BY expires_at,id LIMIT 100
                """, r => r.GetGuid(0), ("now", await control.Now(scan)));
        else
            ids = await scan.Read("""
                SELECT reservation_id FROM pending_job WHERE @manual OR next_due<=now()
                ORDER BY next_due,reservation_id LIMIT 100
                """, r => r.GetGuid(0), ("manual", manual));

        foreach (Guid id in ids)
        {
            try { await ProcessCandidate(worker, id, manual); }
            catch (System.Data.Common.DbException error) when (!manual && error.SqlState == "55P03")
            {
                // PostgreSQL rolls back this candidate; a later pass can retry it.
            }
        }
        return ids.Count;
    }

    async Task ProcessCandidate(string worker, Guid id, bool manual)
    {
        await using var connection = await db.Open();
        await using var sql = new Sql(connection, await connection.BeginTransactionAsync());
        // A background candidate may yield to a contested row without aborting the pass.
        if (!manual) await sql.Exec("SET LOCAL lock_timeout = '250ms'");
        var current = await Load(sql, id, locked: true);
        if (current is null) return;
        if (worker == "expiry")
        {
            var now = await control.Now(sql);
            if (current.Status == "CONFIRMED" && current.Effective(now).Status == "EXPIRED")
            {
                await Settle(sql, current, "EXPIRED", now);
                await Audit(sql, id, Guid.NewGuid(), Guid.NewGuid(), "EXPIRED");
                await Commit(sql, id);
            }
        }
        else if (current.Status == "PENDING")
        {
            var traces = await sql.Read("SELECT correlation_id,next_due<=clock_timestamp() FROM pending_job WHERE reservation_id=@id",
                r => (Correlation: r.GetGuid(0), Due: r.GetBoolean(1)), ("id", id));
            var job = traces.Single();
            if (!manual && !job.Due) return;
            if (await control.Adapter(sql) == "READY")
            {
                var result = await Allocate(sql, current, initial: false);
                await Audit(sql, id, job.Correlation, Guid.NewGuid(), result.Status);
                await sql.Exec("DELETE FROM pending_job WHERE reservation_id=@id", ("id", id));
                await Commit(sql, id);
            }
            else
            {
                await sql.Exec("UPDATE pending_job SET next_due=clock_timestamp()+interval '1 second' WHERE reservation_id=@id", ("id", id));
                await sql.Commit();
            }
        }
    }

    async Task<Reservation> Allocate(Sql sql, Reservation current, bool initial)
    {
        var stocks = new List<Stock?>();
        foreach (var line in current.Lines)
        {
            var results = await sql.Read("""
                SELECT on_hand,held,unit_price FROM stock WHERE pharmacy_id=@pharmacy AND product_id=@product FOR UPDATE
                """, r => new Stock(r.GetInt32(0), r.GetInt32(1), r.GetDecimal(2)),
                ("pharmacy", current.PharmacyId), ("product", line.ProductId));
            stocks.Add(results.SingleOrDefault());
        }
        var now = await control.Now(sql);
        int version = initial ? current.Version : current.Version + 1;
        if (current.Lines.Where((line, i) => stocks[i] is not { } stock || stock.OnHand - stock.Held < line.Qty).Any())
        {
            await sql.Exec("""
                UPDATE reservation SET status='REJECTED', terminal_at=@now, version=@version, reason='INSUFFICIENT_STOCK' WHERE id=@id
                """, ("id", current.Id), ("now", now), ("version", version));
            return current with { Status = "REJECTED", TerminalAt = Protocol.Stamp(now),
                Reason = "INSUFFICIENT_STOCK", Version = version };
        }
        var quoted = new List<ReservationLine>();
        for (int i = 0; i < current.Lines.Length; i++)
        {
            var line = current.Lines[i];
            decimal price = stocks[i]!.UnitPrice;
            await sql.Exec("""
                UPDATE stock SET held=held+@qty,version=version+1 WHERE pharmacy_id=@pharmacy AND product_id=@product
                """, ("qty", line.Qty), ("pharmacy", current.PharmacyId), ("product", line.ProductId));
            await sql.Exec("""
                INSERT INTO allocation(reservation_id,pharmacy_id,product_id,qty,unit_price,lifecycle)
                VALUES (@id,@pharmacy,@product,@qty,@price,'ACTIVE')
                """, ("id", current.Id), ("pharmacy", current.PharmacyId), ("product", line.ProductId), ("qty", line.Qty), ("price", price));
            await sql.Exec("UPDATE reservation_line SET price_snapshot=@price WHERE reservation_id=@id AND product_id=@product",
                ("price", price), ("id", current.Id), ("product", line.ProductId));
            quoted.Add(line with { PriceSnapshot = new(Sql.Money(price)) });
        }
        var expires = now.AddSeconds(ttlSeconds);
        await sql.Exec("""
            UPDATE reservation SET status='CONFIRMED',confirmed_at=@now,expires_at=@expires,version=@version WHERE id=@id
            """, ("id", current.Id), ("now", now), ("expires", expires), ("version", version));
        return current with { Status = "CONFIRMED", ConfirmedAt = Protocol.Stamp(now),
            ExpiresAt = Protocol.Stamp(expires), Version = version, Lines = quoted.ToArray() };
    }

    static async Task<Reservation> Settle(Sql sql, Reservation current, string status, DateTimeOffset now)
    {
        bool collected = status == "COLLECTED";
        foreach (var line in current.Lines)
        {
            int changed = await sql.Exec("""
                UPDATE allocation SET lifecycle=@lifecycle
                WHERE reservation_id=@id AND product_id=@product AND lifecycle='ACTIVE' AND qty=@qty
                """, ("lifecycle", collected ? "COLLECTED" : "RELEASED"), ("id", current.Id), ("product", line.ProductId), ("qty", line.Qty));
            if (changed != 1) throw new InvalidOperationException("Expected one active allocation per line");
            await sql.Exec("""
                UPDATE stock SET held=held-@qty,on_hand=on_hand-@decrement,version=version+1
                WHERE pharmacy_id=@pharmacy AND product_id=@product
                """, ("qty", line.Qty), ("decrement", collected ? line.Qty : 0),
                ("pharmacy", current.PharmacyId), ("product", line.ProductId));
        }
        await sql.Exec("UPDATE reservation SET status=@status,terminal_at=@now,version=version+1 WHERE id=@id",
            ("status", status), ("now", now), ("id", current.Id));
        return current with { Status = status, TerminalAt = Protocol.Stamp(now), Version = current.Version + 1 };
    }

    async Task Audit(Sql sql, Guid id, Guid correlation, Guid eventId, string outcome) =>
        await sql.Exec("""
            INSERT INTO audit(audit_id,reservation_id,correlation_id,event_id,timestamp,outcome)
            VALUES (@audit,@id,@correlation,@event,@now,@outcome)
            """, ("audit", Guid.NewGuid()), ("id", id), ("correlation", correlation), ("event", eventId),
            ("now", await control.Now(sql)), ("outcome", outcome));

    async Task Commit(Sql sql, Guid id)
    {
        await control.Trigger("P0_BEFORE_COMMIT", id);
        await sql.Commit();
        try { await control.Trigger("P0_AFTER_COMMIT", id); }
        catch (System.Data.Common.DbException error) { throw new UncertainCommitException(error); }
        catch (TimeoutException error) { throw new UncertainCommitException(error); }
    }

    static Task<bool> Known(Sql sql, string table, string name) => table switch
    {
        "pharmacy" => sql.Exists("SELECT EXISTS(SELECT 1 FROM pharmacy WHERE id=@id)", ("id", name)),
        "product" => sql.Exists("SELECT EXISTS(SELECT 1 FROM product WHERE id=@id)", ("id", name)),
        _ => throw new ArgumentOutOfRangeException(nameof(table))
    };

    static async Task<Reservation?> Load(Sql sql, Guid id, bool locked, Principal? actor = null)
    {
        const string select = """
            SELECT pharmacy_id,status,created_at,confirmed_at,expires_at,terminal_at,version,reason
            FROM reservation WHERE id=@id
            """;
        var (scope, parameters) = actor?.Role switch
        {
            null => ("", new (string, object?)[] { ("id", id) }),
            "BUYER" => (" AND principal=@scope", new (string, object?)[] { ("id", id), ("scope", actor.Id) }),
            "PHARMACY" => (" AND pharmacy_id=@scope", new (string, object?)[] { ("id", id), ("scope", actor.Pharmacy!) }),
            _ => throw new InvalidOperationException("Unsupported reservation actor")
        };
        var rows = await sql.Read(select + scope + (locked ? " FOR UPDATE" : ""), r =>
            new Reservation(id, r.GetString(0), r.GetString(1), [], Protocol.Stamp(Sql.Utc(r, 2)),
                r.IsDBNull(3) ? null : Protocol.Stamp(Sql.Utc(r, 3)),
                r.IsDBNull(4) ? null : Protocol.Stamp(Sql.Utc(r, 4)),
                r.IsDBNull(5) ? null : Protocol.Stamp(Sql.Utc(r, 5)), r.GetInt32(6),
                r.IsDBNull(7) ? null : r.GetString(7)), parameters);
        if (rows.Count == 0) return null;
        var lines = await sql.Read("""
            SELECT product_id,qty,price_snapshot FROM reservation_line WHERE reservation_id=@id ORDER BY product_id COLLATE "C"
            """, r => new ReservationLine(r.GetString(0), r.GetInt32(1),
                r.IsDBNull(2) ? null : new(Sql.Money(r.GetDecimal(2)))), ("id", id));
        return rows.Single() with { Lines = lines.ToArray() };
    }
}
