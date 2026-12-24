#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ListScheduleRuleResult
{
    public IReadOnlyList<ScheduleRuleDto> Items { get; set; } = Array.Empty<ScheduleRuleDto>();

    public int TotalCount { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}
