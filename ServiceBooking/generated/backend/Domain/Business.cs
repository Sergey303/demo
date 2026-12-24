#nullable enable

using System.Collections.Generic;

namespace Demo.ServiceBooking;

public sealed class Business
{
    public Guid Id { get; set; }
    public Guid OwnerAccountId { get; set; }
    public string? Name { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string TimeZoneId { get; set; } = string.Empty;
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
    public string NameSearch { get; set; } = string.Empty;
    public string SlugSearch { get; set; } = string.Empty;
    public string TimeZoneIdSearch { get; set; } = string.Empty;
    public BookingAccount OwnerAccount { get; set; } = null!;
    public ICollection<ScheduleRule> ScheduleRules { get; } = new List<ScheduleRule>();
    public ICollection<BookingSlot> Slots { get; } = new List<BookingSlot>();
}
