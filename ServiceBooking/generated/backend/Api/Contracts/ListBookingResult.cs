#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ListBookingResult
{
    public IReadOnlyList<BookingDto> Items { get; set; } = Array.Empty<BookingDto>();

    public int TotalCount { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}
