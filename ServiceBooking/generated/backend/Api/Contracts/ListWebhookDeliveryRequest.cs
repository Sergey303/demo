#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ListWebhookDeliveryRequest
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public List<ListWebhookDeliveryFilter> Filters { get; set; } = new();

    public List<ListWebhookDeliverySort> Sort { get; set; } = new();
}

public sealed class ListWebhookDeliveryFilter
{
    public string Field { get; set; } = string.Empty;

    public string Operator { get; set; } = "contains";

    public string? Value { get; set; }

    public List<string> Values { get; set; } = new();
}

public sealed class ListWebhookDeliverySort
{
    public string Field { get; set; } = string.Empty;

    public string Direction { get; set; } = "asc";
}
