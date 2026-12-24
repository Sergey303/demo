#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ListScheduleRuleRequest
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public List<ListScheduleRuleFilter> Filters { get; set; } = new();

    public List<ListScheduleRuleSort> Sort { get; set; } = new();
}

public sealed class ListScheduleRuleFilter
{
    public string Field { get; set; } = string.Empty;

    public string Operator { get; set; } = "contains";

    public string? Value { get; set; }

    public List<string> Values { get; set; } = new();
}

public sealed class ListScheduleRuleSort
{
    public string Field { get; set; } = string.Empty;

    public string Direction { get; set; } = "asc";
}
