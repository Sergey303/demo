#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class LookupScheduleRuleRequest
{
    public string? Query { get; set; }
    public int Take { get; set; } = 10;
}
