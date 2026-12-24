#nullable enable

using System.ComponentModel.DataAnnotations;

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class UpdateBookingSlotRequest
{
    public Guid BusinessId { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public int Capacity { get; set; }
    [Required]
    [MaxLength(16)]
    public string Mode { get; set; } = string.Empty;
    public bool IsOpen { get; set; }
}
