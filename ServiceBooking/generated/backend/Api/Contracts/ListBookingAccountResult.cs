#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ListBookingAccountResult
{
    public IReadOnlyList<BookingAccountDto> Items { get; set; } = Array.Empty<BookingAccountDto>();

    public int TotalCount { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}
