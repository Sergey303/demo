#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ScheduleRuleDto
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public int Weekday { get; set; }
    public int StartMinute { get; set; }
    public int EndMinute { get; set; }
    public int Capacity { get; set; }
    public string Mode { get; set; } = string.Empty;
}
