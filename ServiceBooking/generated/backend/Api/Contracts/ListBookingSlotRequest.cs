#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ListBookingSlotRequest
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public List<ListBookingSlotFilter> Filters { get; set; } = new();

    public List<ListBookingSlotSort> Sort { get; set; } = new();
}

public sealed class ListBookingSlotFilter
{
    public string Field { get; set; } = string.Empty;

    public string Operator { get; set; } = "contains";

    public string? Value { get; set; }

    public List<string> Values { get; set; } = new();
}

public sealed class ListBookingSlotSort
{
    public string Field { get; set; } = string.Empty;

    public string Direction { get; set; } = "asc";
}
