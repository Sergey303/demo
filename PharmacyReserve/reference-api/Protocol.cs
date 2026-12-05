using System.Text.Json;
using System.Text.RegularExpressions;

public sealed record Principal(string Id, string Role, string? Pharmacy);
public sealed record RequestLine(string ProductId, int Qty);
public sealed record CreateRequest(string PharmacyId, RequestLine[] Lines);
public sealed record CollectRequest(Guid EventId, int ExpectedVersion);
public sealed record Price(string UnitPrice, string Currency = "RUB");
public sealed record ReservationLine(string ProductId, int Qty, Price? PriceSnapshot);
public sealed record Reservation(Guid Id, string PharmacyId, string Status, ReservationLine[] Lines,
    string CreatedAt, string? ConfirmedAt, string? ExpiresAt, string? TerminalAt, int Version,
    string? Reason = null, string? PendingAction = null)
{
    public Reservation Effective(DateTimeOffset now) =>
        Status == "CONFIRMED" && PendingAction == null && now >= DateTimeOffset.Parse(ExpiresAt!)
            ? this with { Status = "EXPIRED" } : this;
}

public sealed record Reply(int Status, string Body, Guid Correlation, string? Location = null)
{
    public static Reply Json(int status, object value, Guid correlation, string? location = null) =>
        new(status, JsonSerializer.Serialize(value, Protocol.Json), correlation, location);
    public static Reply Error(int status, string code, Guid correlation, Guid? reservationId = null)
    {
        string title = status switch
        {
            400 => "Bad Request", 401 => "Unauthorized", 403 => "Forbidden", 404 => "Not Found",
            409 => "Conflict", 413 => "Content Too Large", 415 => "Unsupported Media Type",
            503 => "Service Unavailable", _ => throw new ArgumentOutOfRangeException(nameof(status))
        };
        var body = new Dictionary<string, object>
        {
            ["type"] = "about:blank", ["title"] = title, ["status"] = status,
            ["code"] = code, ["correlationId"] = correlation
        };
        if (reservationId.HasValue) body.Add("reservationId", reservationId.Value);
        return Json(status, body, correlation, reservationId.HasValue ? $"/reservations/{reservationId}" : null);
    }
}

public sealed class InputError(int status, string code) : Exception(code)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}

public static class Protocol
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public static bool Identifier(string? value) =>
        value is not null && Regex.IsMatch(value, @"\A[A-Z0-9][A-Z0-9_-]{0,31}\z");
    public static bool Key(string? value) =>
        value is not null && Regex.IsMatch(value, @"\A[A-Za-z0-9._-]{1,64}\z");
    public static bool Uuid(string? value, out Guid id)
    {
        id = default;
        return value is { Length: 36 } && Guid.TryParseExact(value, "D", out id);
    }
    public static string Stamp(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture);
    public static InputError Invalid() => new(400, "VALIDATION_ERROR");
    public static void Exact(JsonElement json, params string[] fields)
    {
        if (json.ValueKind != JsonValueKind.Object) throw Invalid();
        string[] names;
        try { names = json.EnumerateObject().Select(x => x.Name).ToArray(); }
        catch (InvalidOperationException) { throw Invalid(); } // Invalid Unicode in a property name.
        if (names.Length != fields.Length || !fields.All(names.Contains)) throw Invalid();
    }
    public static string Text(JsonElement el)
    {
        if (el.ValueKind != JsonValueKind.String) throw Invalid();
        try { return el.GetString()!; }
        catch (InvalidOperationException) { throw Invalid(); } // Invalid Unicode in a string value.
    }
    public static int Number(JsonElement el, int min, int max = int.MaxValue)
    {
        if (el.ValueKind != JsonValueKind.Number) throw Invalid();
        string token = el.GetRawText();
        int exponentAt = token.IndexOfAny(['e', 'E']);
        string significand = exponentAt < 0 ? token : token[..exponentAt];
        bool negative = significand.StartsWith('-');
        if (negative) significand = significand[1..];
        int dot = significand.IndexOf('.');
        int fractionLength = dot < 0 ? 0 : significand.Length - dot - 1;
        string digits = significand.Replace(".", "").TrimStart('0');
        if (digits.Length == 0) return min == 0 ? 0 : throw Invalid();
        if (negative) throw Invalid();
        int exponent = 0;
        if (exponentAt >= 0 && !int.TryParse(token.AsSpan(exponentAt + 1),
                System.Globalization.NumberStyles.AllowLeadingSign,
                System.Globalization.CultureInfo.InvariantCulture, out exponent)) throw Invalid();
        long scale = (long)exponent - fractionLength;
        if (scale < 0)
        {
            if (-scale >= digits.Length || digits.TrimEnd('0').Length > digits.Length + scale) throw Invalid();
            digits = digits[..(digits.Length + (int)scale)];
        }
        else if (digits.Length + scale > 10) throw Invalid();
        else if (scale > 0) digits += new string('0', (int)scale);
        if (!int.TryParse(digits, out int number) || number < min || number > max) throw Invalid();
        return number;
    }
    public static CreateRequest ParseCreate(JsonElement json)
    {
        Exact(json, "pharmacyId", "lines");
        string pharmacy = Text(json.GetProperty("pharmacyId"));
        var lines = json.GetProperty("lines");
        if (!Identifier(pharmacy) || lines.ValueKind != JsonValueKind.Array ||
            lines.GetArrayLength() is < 1 or > 20) throw Invalid();
        var normalized = new SortedDictionary<string, RequestLine>(StringComparer.Ordinal);
        foreach (var line in lines.EnumerateArray())
        {
            Exact(line, "productId", "qty");
            string product = Text(line.GetProperty("productId"));
            if (!Identifier(product) || !normalized.TryAdd(product, new(product, Number(line.GetProperty("qty"), 1, 100))))
                throw Invalid();
        }
        return new(pharmacy, normalized.Values.ToArray());
    }
    public static CollectRequest ParseCollect(JsonElement json)
    {
        Exact(json, "eventId", "expectedVersion");
        if (!Uuid(Text(json.GetProperty("eventId")), out var eventId)) throw Invalid();
        return new(eventId, Number(json.GetProperty("expectedVersion"), 1));
    }
    public static async Task<JsonDocument?> ReadInput(HttpRequest request, bool needsBody)
    {
        const int limit = 16 * 1024;
        if (request.ContentLength > limit) throw new InputError(413, "REQUEST_TOO_LARGE");
        using var content = new MemoryStream();
        var buffer = new byte[4096];
        int count;
        while ((count = await request.Body.ReadAsync(buffer, request.HttpContext.RequestAborted)) > 0)
        {
            if (content.Length + count > limit) throw new InputError(413, "REQUEST_TOO_LARGE");
            content.Write(buffer, 0, count);
        }
        if (!needsBody)
        {
            if (content.Length != 0) throw Invalid();
            return null;
        }
        if (content.Length == 0) throw Invalid();
        if (!System.Net.Http.Headers.MediaTypeHeaderValue.TryParse(request.ContentType, out var media) ||
            !string.Equals(media.MediaType, "application/json", StringComparison.OrdinalIgnoreCase) ||
            media.Parameters.Count > 1 ||
            (media.Parameters.Count == 1 &&
                !string.Equals(media.CharSet?.Trim('"'), "utf-8", StringComparison.OrdinalIgnoreCase)))
            throw new InputError(415, "UNSUPPORTED_MEDIA_TYPE");
        try { return JsonDocument.Parse(content.ToArray()); }
        catch (JsonException) { throw Invalid(); }
    }
}
