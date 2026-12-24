#nullable enable

namespace Demo.ServiceBooking.Api.Contracts;

public sealed class ListBusinessResult
{
    public IReadOnlyList<BusinessDto> Items { get; set; } = Array.Empty<BusinessDto>();

    public int TotalCount { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}
