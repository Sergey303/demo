#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ListBookingSlotResult
{
    public IReadOnlyList<BookingSlotDto> Items { get; set; } = Array.Empty<BookingSlotDto>();

    public int TotalCount { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}
