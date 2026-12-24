#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class WebhookDeliveryLookupDto
{
    public string Value { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}
