#nullable enable

using System.ComponentModel.DataAnnotations;

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class UpdateBusinessRequest
{
    public Guid OwnerAccountId { get; set; }
    [MaxLength(140)]
    public string? Name { get; set; }
    [Required]
    [MaxLength(80)]
    public string Slug { get; set; } = string.Empty;
    [Required]
    [MaxLength(80)]
    public string TimeZoneId { get; set; } = string.Empty;
}
