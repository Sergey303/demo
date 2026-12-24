#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ScheduleRuleSuggestionDto
{
    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
}
