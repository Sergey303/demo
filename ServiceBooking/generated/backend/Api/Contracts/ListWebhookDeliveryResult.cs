#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ListWebhookDeliveryResult
{
    public IReadOnlyList<WebhookDeliveryDto> Items { get; set; } = Array.Empty<WebhookDeliveryDto>();

    public int TotalCount { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}
