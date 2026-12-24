#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ListBookingAccountRequest
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public List<ListBookingAccountFilter> Filters { get; set; } = new();

    public List<ListBookingAccountSort> Sort { get; set; } = new();
}

public sealed class ListBookingAccountFilter
{
    public string Field { get; set; } = string.Empty;

    public string Operator { get; set; } = "contains";

    public string? Value { get; set; }

    public List<string> Values { get; set; } = new();
}

public sealed class ListBookingAccountSort
{
    public string Field { get; set; } = string.Empty;

    public string Direction { get; set; } = "asc";
}
