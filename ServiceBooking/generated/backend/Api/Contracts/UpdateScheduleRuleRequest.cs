#nullable enable

using System.ComponentModel.DataAnnotations;

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class UpdateScheduleRuleRequest
{
    public Guid BusinessId { get; set; }
    public int Weekday { get; set; }
    public int StartMinute { get; set; }
    public int EndMinute { get; set; }
    public int Capacity { get; set; }
    [Required]
    [MaxLength(16)]
    public string Mode { get; set; } = string.Empty;
}
