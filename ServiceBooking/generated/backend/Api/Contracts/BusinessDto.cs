#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class BusinessDto
{
    public Guid Id { get; set; }
    public Guid OwnerAccountId { get; set; }
    public string? Name { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string TimeZoneId { get; set; } = string.Empty;
}
