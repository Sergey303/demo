#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ListBookingRequest
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public List<ListBookingFilter> Filters { get; set; } = new();

    public List<ListBookingSort> Sort { get; set; } = new();
}

public sealed class ListBookingFilter
{
    public string Field { get; set; } = string.Empty;

    public string Operator { get; set; } = "contains";

    public string? Value { get; set; }

    public List<string> Values { get; set; } = new();
}

public sealed class ListBookingSort
{
    public string Field { get; set; } = string.Empty;

    public string Direction { get; set; } = "asc";
}
