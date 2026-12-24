#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class BookingSlotDto
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public int Capacity { get; set; }
    public string Mode { get; set; } = string.Empty;
    public bool IsOpen { get; set; }
}
