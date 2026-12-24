#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class SuggestRolePermissionRequest
{
    public string? Query { get; set; }

    public int Take { get; set; } = 10;
}
