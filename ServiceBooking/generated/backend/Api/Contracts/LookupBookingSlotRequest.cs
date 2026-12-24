#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class LookupBookingSlotRequest
{
    public string? Query { get; set; }
    public int Take { get; set; } = 10;
}
