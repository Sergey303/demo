using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;

int passed = 0;
CreateRequest Parse(string payload)
{
    using var json = JsonDocument.Parse(payload);
    return Protocol.ParseCreate(json.RootElement);
}
string Line(string qty) => $$"""{"pharmacyId":"P1","lines":[{"productId":"A","qty":{{qty}}}]}""";
void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    Console.WriteLine($"PASS {name}");
    passed++;
}
void Invalid(string body, string name)
{
    try { Parse(body); }
    catch (InputError error) { Check(error.Status == 400, name); return; }
    throw new Exception(name);
}

Check(Parse(Line("1.0")).Lines[0] == Parse(Line("1e0")).Lines[0], "integral notation");
Invalid(Line("1.2"), "fraction rejected");
Invalid(Line("1.000000000000000000000000000001"), "sub-decimal-precision fraction rejected");
Check(Parse(Line("1000e-3")).Lines[0].Qty == 1, "exponent moves decimal exactly");
Invalid(Line("1e3000000"), "large exponent rejected without materializing zeros");
Invalid(Line("0"), "zero rejected");
Invalid(Line("\"1\""), "string rejected");
Invalid(Line("101"), "qty cap");
Check(Parse(Line("100")).Lines[0].Qty == 100, "qty upper bound");
Invalid("""{"pharmacyId":"P1","pharmacyId":"P1","lines":[{"productId":"A","qty":1}]}""", "duplicate JSON property");
Invalid("""{"pharmacyId":"P1","lines":[{"productId":"A","qty":1},{"productId":"A","qty":1}]}""", "duplicate product");
Invalid("""{"pharmacyId":"P1","principal":"buyer-b","lines":[{"productId":"A","qty":1}]}""", "principal injection rejected");
Invalid("""{"pharmacyId":"\uD800","lines":[{"productId":"A","qty":1}]}""", "lone surrogate in value");
Invalid("""{"pharmacyId":"P1","lines":[{"\uDC00":"A","qty":1}]}""", "lone surrogate in property name");
Check(Parse("""{"pharmacyId":"P1","lines":[{"productId":"B","qty":1},{"productId":"A","qty":1}]}""")
    .Lines.Select(l => l.ProductId).SequenceEqual(["A","B"]), "ordinal normalization");
string Many(int count) => JsonSerializer.Serialize(new { pharmacyId = "P1",
    lines = Enumerable.Range(1,count).Select(i => new { productId = $"P{i}", qty = 1 }) });
Check(Parse(Many(20)).Lines.Length == 20, "20 lines accepted");
Invalid(Many(21), "21 lines rejected");
var now = DateTimeOffset.Parse("2030-01-01T23:50:00.000Z");
var expires = now.AddMinutes(30);
var confirmed = new Reservation(Guid.NewGuid(),"P1","CONFIRMED",[],Protocol.Stamp(now),Protocol.Stamp(now),
    Protocol.Stamp(expires),null,1);
Check(confirmed.ExpiresAt == "2030-01-02T00:20:00.000Z", "UTC midnight");
Check(confirmed.Effective(expires.AddMilliseconds(-1)).Status == "CONFIRMED", "before expiry");
Check(confirmed.Effective(expires) is { Status:"EXPIRED", TerminalAt:null, Version:1 }, "exact expiry projection");
var errorReply = Reply.Error(409,"INSUFFICIENT_STOCK",Guid.NewGuid(),confirmed.Id);
using var errorBody = JsonDocument.Parse(errorReply.Body);
Check(errorBody.RootElement.GetProperty("reservationId").GetGuid() == confirmed.Id &&
      errorReply.Location == $"/reservations/{confirmed.Id}", "409 rejection location and correlation");
async Task Input(string data, string? media, bool required, int? status, string name)
{
    var ctx = new DefaultHttpContext();
    ctx.Request.ContentType = media;
    using var stream = new MemoryStream(Encoding.UTF8.GetBytes(data));
    ctx.Request.Body = stream;
    int? actual = null;
    try { using var document = await Protocol.ReadInput(ctx.Request, required); }
    catch (InputError error) { actual = error.Status; }
    Check(actual == status, name);
}
await Input("",null,false,null,"empty cancel");
await Input("x","text/plain",false,400,"nonempty cancel overrides media");
await Input("x","text/plain",true,415,"unsupported create media");
await Input("{}", "application/json; charset=utf-8",true,null,"UTF-8 JSON media");
await Input("{}", "application/json; charset=\"UTF-8\"",true,null,"quoted UTF-8 JSON media");
await Input("{}", "application/json; charset=utf-16",true,415,"non-UTF-8 charset rejected");
await Input("{}", "application/json; profile=test",true,415,"unknown media parameter rejected");
await Input("{}", "application/json; charset=utf-8; charset=utf-16",true,415,"duplicate charset rejected");
using var collectBody = JsonDocument.Parse("""{"eventId":"00000000-0000-4000-8000-000000000002","expectedVersion":10e-1}""");
Check(Protocol.ParseCollect(collectBody.RootElement).ExpectedVersion == 1, "mathematically integral expectedVersion");
await Input(new string('x',16*1024+1),"text/plain",true,413,"bounded streamed body");
Console.WriteLine($"{passed} protocol checks passed");
