#nullable enable

using System.ComponentModel.DataAnnotations;

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class UpdateBookingAccountRequest
{
    [Required]
    [MaxLength(80)]
    public string FirstName { get; set; } = string.Empty;
    [Required]
    [MaxLength(80)]
    public string LastName { get; set; } = string.Empty;
    [Required]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;
}
