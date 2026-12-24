#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class WebhookDeliverySuggestionDto
{
    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
}
