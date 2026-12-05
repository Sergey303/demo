using System.Data.Common;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
builder.Logging.AddFilter("Npgsql", LogLevel.Warning);
bool test = builder.Configuration["Profile"] == "TEST";
int port = builder.Configuration.GetValue("PublicPort", 5080);
int testPort = builder.Configuration.GetValue("TestPort", 5081);
int ttl = builder.Configuration.GetValue("TtlSeconds", 1800);
if (ttl is < 1 or > 86400 || (test && port == testPort)) throw new InvalidOperationException("Invalid ports or TTL");
string connectionString = builder.Configuration["Database"]
    ?? throw new InvalidOperationException("Database connection configuration required");
var principals = new[]
{
    new Principal("buyer-a", "BUYER", null), new Principal("buyer-b", "BUYER", null),
    new Principal("clerk-1", "PHARMACY", "P1"), new Principal("clerk-2", "PHARMACY", "P2")
};
var credentials = principals.ToDictionary(p => p, p => builder.Configuration[$"Credentials:{p.Id}"]);
string? testCredential = builder.Configuration["Credentials:test-operator"];
var enabledCredentials = credentials.Values.Concat(test ? [testCredential] : []).ToArray();
if (enabledCredentials.Any(string.IsNullOrWhiteSpace) ||
    enabledCredentials.Distinct(StringComparer.Ordinal).Count() != enabledCredentials.Length)
    throw new InvalidOperationException("Configure distinct nonempty credentials for enabled principals");

builder.WebHost.ConfigureKestrel(k =>
{
    k.Listen(IPAddress.Loopback, port);
    if (test) k.Listen(IPAddress.Loopback, testPort);
    k.Limits.MaxRequestBodySize = null; // Protocol reader enforces 16 KiB after authorization.
});
var db = new Database(connectionString);
var control = new DemoControl(db, test);
var service = new Reservations(db, control, ttl);
builder.Services.AddSingleton(control);
builder.Services.AddSingleton(db);
builder.Services.AddSingleton(service);
builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<Observability>();
var app = builder.Build();
await db.Migrate();

app.Use(async (context, next) =>
{
    bool internalPort = test && context.Connection.LocalPort == testPort;
    bool internalPath = context.Request.Path.StartsWithSegments("/internal");
    Guid correlation = Protocol.Uuid(One(context.Request, "X-Correlation-Id"), out var corr) ? corr : Guid.NewGuid();
    if (internalPort != internalPath)
    {
        await Write(context, Reply.Error(404, "NOT_FOUND", correlation));
        return;
    }
    await next(context);
});

app.MapGet("/ready", async (HttpContext ctx) =>
{
    if (!control.EnterPublic())
    {
        ctx.Response.StatusCode = 503;
        return;
    }
    try { await using var conn = await db.Open(); ctx.Response.StatusCode = 204; }
    catch (Exception error) when (error is DbException or TimeoutException) { ctx.Response.StatusCode = 503; }
    finally { control.ExitPublic(); }
});
app.MapGet("/pharmacies/{id}/availability", (HttpContext ctx, string id) => Run(ctx, null, (actor, corr) =>
{
    string? product = ctx.Request.Query.TryGetValue("productId", out var values) && values.Count == 1
        ? values[0] : null;
    if (!Protocol.Identifier(id) || !Protocol.Identifier(product) || ctx.Request.Query.Count != 1) throw Protocol.Invalid();
    return service.Availability(id, product!, corr);
}, allowQuery: true));
app.MapPost("/reservations", (HttpContext ctx) => Run(ctx, "BUYER", async (actor, corr) =>
{
    using var body = await Protocol.ReadInput(ctx.Request, true);
    string? key = One(ctx.Request, "Idempotency-Key");
    if (!Protocol.Key(key)) throw Protocol.Invalid();
    return await service.Create(Protocol.ParseCreate(body!.RootElement), actor, key!, corr);
}));
app.MapGet("/reservations/{id}", (HttpContext ctx, string id) => Run(ctx, null, (actor, corr) =>
    service.Get(ParseId(id), actor, corr)));
app.MapPost("/reservations/{id}/cancel", (HttpContext ctx, string id) => Run(ctx, "BUYER", async (actor, corr) =>
{
    await Protocol.ReadInput(ctx.Request, false);
    return await service.Act(ParseId(id), actor, corr, null);
}));
app.MapPost("/reservations/{id}/collect", (HttpContext ctx, string id) => Run(ctx, "PHARMACY", async (actor, corr) =>
{
    using var body = await Protocol.ReadInput(ctx.Request, true);
    return await service.Act(ParseId(id), actor, corr, Protocol.ParseCollect(body!.RootElement));
}));
if (test)
{
    foreach (var (method, operation) in new (string, string)[]
    {
        ("POST","reset"), ("PUT","workers"), ("POST","tick"), ("PUT","clock"),
        ("PUT","adapter"), ("PUT","stock"), ("PUT","fault"), ("GET","fault"), ("PUT","link")
    })
    {
        app.MapMethods($"/internal/test/{operation}", [method], (HttpContext ctx) =>
            Run(ctx, "TEST_OPERATOR", async (actor, corr) =>
            {
                using var body = method == "GET" ? null : await Protocol.ReadInput(ctx.Request, true);
                var result = await control.Execute(method == "GET" ? "fault-get" : operation,
                    body?.RootElement ?? default, service);
                return Reply.Json(200, result, corr);
            }));
    }
}
await app.RunAsync();

async Task Run(HttpContext ctx, string? role, Func<Principal, Guid, Task<Reply>> execute, bool allowQuery = false)
{
    Guid corr = Guid.NewGuid();
    bool correlationValid = !ctx.Request.Headers.ContainsKey("X-Correlation-Id") ||
        Protocol.Uuid(One(ctx.Request, "X-Correlation-Id"), out corr);
    if (!correlationValid) corr = Guid.NewGuid();
    try
    {
        Principal? actor = Authenticate(ctx.Request);
        if (actor == null) { await Write(ctx, Reply.Error(401, "UNAUTHENTICATED", corr)); return; }
        if ((role is not null && actor.Role != role) || (role is null && actor.Role == "TEST_OPERATOR"))
        {
            await Write(ctx, Reply.Error(403, "FORBIDDEN", corr));
            return;
        }
        if (!correlationValid || (!allowQuery && ctx.Request.Query.Count != 0)) throw Protocol.Invalid();
        bool trackPublic = actor.Role != "TEST_OPERATOR";
        if (trackPublic && !control.EnterPublic())
        {
            await Write(ctx, Reply.Error(503, "SERVICE_UNAVAILABLE", corr));
            return;
        }
        try
        {
            var reply = await execute(actor, corr);
            await Write(ctx, reply);
            app.Logger.LogInformation("HTTP {Status} correlation={CorrelationId}", reply.Status, reply.Correlation);
        }
        finally { if (trackPublic) control.ExitPublic(); }
    }
    catch (InputError input) { await Write(ctx, Reply.Error(input.Status, input.Code, corr)); }
    catch (Exception error) when (error is DropResponseException or UncertainCommitException)
    {
        app.Logger.LogWarning("Response aborted correlation={CorrelationId} ({ErrorType})", corr, error.GetType().Name);
        ctx.Abort();
    }
    catch (Exception error) when (error is DbException or TimeoutException)
    {
        app.Logger.LogWarning("Database unavailable correlation={CorrelationId} ({ErrorType})", corr, error.GetType().Name);
        await Write(ctx, Reply.Error(503, "SERVICE_UNAVAILABLE", corr));
    }
}

Principal? Authenticate(HttpRequest request)
{
    string? header = One(request, "Authorization");
    if (header == null || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null;
    byte[] supplied = SHA256.HashData(Encoding.UTF8.GetBytes(header[7..]));
    bool Matches(string? credential) => credential is not null &&
        CryptographicOperations.FixedTimeEquals(supplied, SHA256.HashData(Encoding.UTF8.GetBytes(credential)));
    if (test && Matches(testCredential)) return new("test-operator", "TEST_OPERATOR", null);
    return credentials.FirstOrDefault(entry => Matches(entry.Value)).Key;
}

static string? One(HttpRequest request, string header) =>
    request.Headers.TryGetValue(header, out var values) && values.Count == 1 ? values[0] : null;
static Guid ParseId(string value) => Protocol.Uuid(value, out var id) ? id : throw Protocol.Invalid();

static async Task Write(HttpContext ctx, Reply reply)
{
    ctx.Response.StatusCode = reply.Status;
    ctx.Response.Headers.CacheControl = "no-store";
    ctx.Response.Headers["X-Correlation-Id"] = reply.Correlation.ToString();
    if (reply.Status == 401) ctx.Response.Headers.WWWAuthenticate = "Bearer";
    if (reply.Location != null) ctx.Response.Headers.Location = reply.Location;
    ctx.Response.ContentType = reply.Status < 400 ? "application/json" : "application/problem+json";
    await ctx.Response.WriteAsync(reply.Body);
}
