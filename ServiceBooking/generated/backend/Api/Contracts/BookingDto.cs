#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class BookingDto
{
    public Guid Id { get; set; }
    public Guid SlotId { get; set; }
    public Guid ClientAccountId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
}
