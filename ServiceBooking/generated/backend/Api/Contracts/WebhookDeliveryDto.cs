#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class WebhookDeliveryDto
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public int Attempts { get; set; }
    public DateTime NextAttemptAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
