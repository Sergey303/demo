#nullable enable

using System.Collections.Generic;

namespace Demo.ServiceBooking;

public sealed class BookingSlot
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public int Capacity { get; set; }
    public string Mode { get; set; } = string.Empty;
    public bool IsOpen { get; set; }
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
    public string ModeSearch { get; set; } = string.Empty;
    public Business Business { get; set; } = null!;
    public ICollection<Booking> Bookings { get; } = new List<Booking>();
}
