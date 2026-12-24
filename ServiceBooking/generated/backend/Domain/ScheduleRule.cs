#nullable enable

namespace Demo.ServiceBooking;

public sealed class ScheduleRule
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public int Weekday { get; set; }
    public int StartMinute { get; set; }
    public int EndMinute { get; set; }
    public int Capacity { get; set; }
    public string Mode { get; set; } = string.Empty;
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
}
