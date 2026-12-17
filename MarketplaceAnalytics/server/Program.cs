var seed = Seed.Create();
if (args.Contains("--self-test")) { FifoTests.Run(seed); return; }
if (args.Contains("--benchmark")) { FifoTests.Benchmark(); return; }
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var dbPath = Path.GetFullPath(Environment.GetEnvironmentVariable("MARKET_DB") ?? Path.Combine(app.Environment.ContentRootPath, "market.db"));
var store = new SqliteStore(dbPath, Path.Combine(app.Environment.ContentRootPath, "report.sql"));
store.Initialize(seed);
var canReset = Environment.GetEnvironmentVariable("MARKET_ENABLE_RESET") == "1";
app.Use(async (context, next) =>
{
    var req = context.Request;
    if (req.Host.Host is not ("localhost" or "127.0.0.1" or "[::1]"))
    {
        context.Response.StatusCode = 400; return;
    }
    if (HttpMethods.IsPost(req.Method) &&
        (req.Headers["X-MARKET-Intent"] != "write" ||
         (req.Headers.TryGetValue("Origin", out var origin) && origin != $"{req.Scheme}://{req.Host}")))
    {
        context.Response.StatusCode = 403; return;
    }
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/report", (string? from, string? to, bool? details) =>
{
    from ??= "2026-12-01"; to ??= "2026-12-31";
    if (!Fifo.ValidDate(from) || !Fifo.ValidDate(to) || string.CompareOrdinal(from, to) > 0)
        return Results.BadRequest(new { error = "Некорректный период" });
    var (ops, summary) = store.ReadReport(from, to);
    var calc = Fifo.Run(ops, to);
    var sales = details == false ? [] : calc.Sales.Where(s => string.CompareOrdinal(s.Date, from) >= 0).ToList();
    var receipts = details == false ? [] : ops.Where(x => x.Kind == "receipt" && string.CompareOrdinal(x.Date, from) >= 0 && string.CompareOrdinal(x.Date, to) <= 0).ToList();
    return Results.Ok(new { from, to, canReset, summary, sales, stock = details == false ? calc.Stock.Select(s => s with { Lots = [] }).ToList() : calc.Stock, receipts });
});
app.MapPost("/api/operations", (NewOperation input) =>
{
    try { return Results.Ok(store.Add(input)); }
    catch (InvalidDataException e) { return Results.BadRequest(new { error = e.Message }); }
});
if (canReset) app.MapPost("/api/reset", () => { store.Reset(seed); return Results.Ok(); });
app.MapFallbackToFile("index.html");
app.Run();
