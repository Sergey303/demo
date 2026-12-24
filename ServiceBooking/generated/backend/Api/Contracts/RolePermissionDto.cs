#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class RolePermissionDto
{
    public Guid Id { get; set; }
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }
}
