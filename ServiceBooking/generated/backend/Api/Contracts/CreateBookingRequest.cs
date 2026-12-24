#nullable enable

using System.ComponentModel.DataAnnotations;

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class CreateBookingRequest
{
    public Guid SlotId { get; set; }
    public Guid ClientAccountId { get; set; }
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
}
