static class FifoTests
{
    public static void Run(List<Operation> seed)
    {

        var r = Fifo.Run(seed, "2026-12-31"); var all = r.Sales;
        Check(all.Sum(x => x.Revenue) == 690000 && all.Sum(x => x.Cogs) == 400000 && all.Sum(x => x.Expenses) == 129000 && all.Sum(x => x.Profit) == 161000 && r.Stock.Sum(x => x.Value) == 280000, "baseline");
        Check(Fifo.Run(seed, "2026-12-06").Sales.Where(x => x.Date == "2026-12-06").Single().Cogs == 100000 && Fifo.Run(seed, "2026-12-06").Stock.Sum(x => x.Value) == 400000, "period preserves historical FIFO and closing stock");
        var changed = seed.Append(new Operation(7, "2026-11-30", "receipt", "A", "", 1, 50000, 0, 0, 0)).ToList();
        Check(Fifo.Run(changed, "2026-12-31").Sales.First().Cogs == 130000, "retroactive receipt changes allocations");
        try { Fifo.Run(seed.Append(new Operation(7, "2026-11-29", "sale", "A", "WB", 1, 100, 0, 0, 0)), "9999-12-31"); throw new Exception("overselling accepted"); } catch (InvalidDataException) { Console.WriteLine("PASS overselling / future stock"); }
        try { Fifo.Run(seed.Append(new Operation(7, "2026-12-08", "receipt", "A", "", 1000000, 100000000000, 0, 0, 0)), "9999-12-31"); throw new Exception("unsafe money accepted"); }
        catch (InvalidDataException) { Console.WriteLine("PASS exact money range"); }
        Randomized();
        Console.WriteLine("All 6 business checks passed (500 generated scenarios).");
    }
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL " + name); Console.WriteLine("PASS " + name); }

    static void Randomized()
    {
        var random = new Random(20261217);
        for (int scenario = 0; scenario < 500; scenario++)
        {
            var ops = new List<Operation>(); var units = new List<long>(); var expected = new List<long>();
            for (int step = 0; step < 30; step++)
            {
                var date = new DateOnly(2026, 1, 1).AddDays(step).ToString("yyyy-MM-dd");
                if (units.Count == 0 || random.Next(2) == 0)
                {
                    int q = random.Next(1, 8); long cost = random.Next(1, 100000);
                    ops.Add(new(step + 1, date, "receipt", "A", "", q, cost, 0, 0, 0));
                    for (int i = 0; i < q; i++) units.Add(cost);
                }
                else
                {
                    int q = random.Next(1, units.Count + 1);
                    ops.Add(new(step + 1, date, "sale", "A", step % 2 == 0 ? "Ozon" : "WB", q, 100000, 0, 0, 0));
                    expected.Add(units.Take(q).Sum()); units.RemoveRange(0, q);
                }
            }
            var actual = Fifo.Run(ops.AsEnumerable().Reverse(), "2026-12-31");
            if (!actual.Sales.Select(x => x.Cogs).SequenceEqual(expected) || actual.Stock.Single(x => x.Product == "A").Value != units.Sum() || actual.Stock.Single(x => x.Product == "A").Qty != units.Count)
                throw new Exception($"FAIL generated scenario {scenario}");
        }
        Console.WriteLine("PASS 500 generated scenarios vs independent unit-list oracle");
    }

    public static void Benchmark()
    {
        foreach (int n in new[] { 10000, 100000 })
        {
            var rows = new List<Operation>(n);
            for (int i = 0; i < n / 2; i++)
            {
                var date = new DateOnly(2026, 1, 1).AddDays(i % 365).ToString("yyyy-MM-dd");
                rows.Add(new(i * 2 + 1, date, "receipt", "A", "", 2, 80000, 0, 0, 0));
                rows.Add(new(i * 2 + 2, date, "sale", "A", i % 2 == 0 ? "Ozon" : "WB", 1, 150000, 10000, 5000, 5000));
            }
            var dir = Directory.CreateTempSubdirectory("market-bench-");
            try
            {
                var store = new SqliteStore(Path.Combine(dir.FullName, "bench.db"), "report.sql");
                store.Initialize([]);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                store.Reset(rows);
                var write = clock.Elapsed.TotalMilliseconds;
                var timings = new List<double>();
                for (int k = 0; k < 5; k++)
                {
                    clock.Restart();
                    var (ops, summary) = store.ReadReport("2026-01-01", "2026-12-31");
                    var calc = Fifo.Run(ops, "2026-12-31");
                    var total = summary.Single(x => x.Dimension == "total");
                    if (total.Profit != n / 2 * 50000L || calc.Stock.Sum(x => x.Qty) != n / 2) throw new Exception("Benchmark reconciliation failed");
                    timings.Add(clock.Elapsed.TotalMilliseconds);
                }
                timings.Sort();
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { operations = n, writeMs = Math.Round(write, 1), reportMedianMs = Math.Round(timings[2], 1), reportMaxMs = Math.Round(timings[4], 1), repetitions = 5 }));
            }
            finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); dir.Delete(true); }
        }
    }
}
