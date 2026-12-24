#nullable enable

namespace Demo.ServiceBooking;

public sealed class WebhookDelivery
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public int Attempts { get; set; }
    public DateTime NextAttemptAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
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
    public string EventTypeSearch { get; set; } = string.Empty;
    public string StatusSearch { get; set; } = string.Empty;
    public string PayloadJsonSearch { get; set; } = string.Empty;
    public Booking Booking { get; set; } = null!;
}
