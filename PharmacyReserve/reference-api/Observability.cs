using System.Diagnostics.Metrics;

public sealed class Observability(Database db, DemoControl control, ILogger<Observability> logger) : BackgroundService
{
    readonly Meter meter = new("PharmacyReserve.P0", "1.0.0");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        long pending = 0, drift = 0, ageSeconds = 0;
        meter.CreateObservableGauge("pending.count", () => Interlocked.Read(ref pending));
        meter.CreateObservableGauge("pending.oldest_age", () => Interlocked.Read(ref ageSeconds), unit: "s");
        meter.CreateObservableGauge("inventory.drift_count", () => Interlocked.Read(ref drift));
        using var period = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await period.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var conn = await db.Open();
                await using var sql = new Sql(conn);
                var now = await control.Now(sql);
                var stats = (await sql.Read("""
                    SELECT count(*), coalesce(greatest(0, extract(epoch from (@now-min(created_at))))::bigint,0)
                    FROM reservation WHERE status='PENDING'
                    """, r => (r.GetInt64(0), r.GetInt64(1)), ("now", now))).Single();
                var discrepancy = (await sql.Read("""
                    WITH a AS (SELECT pharmacy_id,product_id,sum(qty) qty FROM allocation
                        WHERE lifecycle='ACTIVE' GROUP BY pharmacy_id,product_id)
                    SELECT count(*) FROM stock s LEFT JOIN a USING(pharmacy_id,product_id)
                    WHERE s.held<>coalesce(a.qty,0)
                    """, r => r.GetInt64(0))).Single();
                Interlocked.Exchange(ref pending, stats.Item1);
                Interlocked.Exchange(ref ageSeconds, stats.Item2);
                Interlocked.Exchange(ref drift, discrepancy);
                if (discrepancy != 0 || stats.Item2 > 30)
                    logger.LogWarning("Pending={Pending} oldest_seconds={Age} stock_drift={Drift}",
                        stats.Item1, stats.Item2, discrepancy);
            }
            catch (Exception error) when (error is System.Data.Common.DbException or TimeoutException)
            {
                logger.LogWarning("Observation pass failed ({ErrorType})", error.GetType().Name);
            }
        }
    }

    public override void Dispose()
    {
        meter.Dispose();
        base.Dispose();
    }
}
