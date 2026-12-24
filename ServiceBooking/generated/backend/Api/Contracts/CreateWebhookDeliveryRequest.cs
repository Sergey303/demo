#nullable enable

using System.ComponentModel.DataAnnotations;

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class CreateWebhookDeliveryRequest
{
    public Guid BookingId { get; set; }
    [Required]
    [MaxLength(50)]
    public string EventType { get; set; } = string.Empty;
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = string.Empty;
    [Required]
    [MaxLength(4000)]
    public string PayloadJson { get; set; } = string.Empty;
    public int Attempts { get; set; }
    public DateTime NextAttemptAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
