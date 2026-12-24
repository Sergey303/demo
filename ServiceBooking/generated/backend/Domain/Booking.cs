#nullable enable

using System.Collections.Generic;

namespace Demo.ServiceBooking;

public sealed class Booking
{
    public Guid Id { get; set; }
    public Guid SlotId { get; set; }
    public Guid ClientAccountId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public DateTime CreationTime { get; set; }
    public Guid? CreatorId { get; set; }
    public Guid? CreatorPositionId { get; set; }
    public DateTime? LastModificationTime { get; set; }
    public Guid? LastModifierId { get; set; }
    public Guid? LastModifierPositionId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletionTime { get; set; }
    public Guid? DeleterId { get; set; }
    public Guid? DeleterPositionId { get; set; }
    public string StatusSearch { get; set; } = string.Empty;
    public BookingSlot Slot { get; set; } = null!;
    public BookingAccount ClientAccount { get; set; } = null!;
    public ICollection<WebhookDelivery> WebhookDeliveries { get; } = new List<WebhookDelivery>();
}
