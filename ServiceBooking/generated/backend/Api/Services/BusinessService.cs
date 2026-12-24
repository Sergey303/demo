#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Api.Customization;
using Demo.ServiceBooking.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Demo.ServiceBooking.Api.Services;

public sealed class BusinessService
{
    private const int MaxPageSize = 100;
    private const int MaxSuggestionCount = 20;
    private readonly ServiceBookingDbContext _db;
    private readonly IReadOnlyList<IRestCreateValidator<Business, CreateBusinessRequest>> _createValidators;
    private readonly IReadOnlyList<IRestUpdateValidator<Business, UpdateBusinessRequest>> _updateValidators;
    private readonly IReadOnlyList<IRestDeleteValidator<Business>> _deleteValidators;
    private readonly IRestCreateMutator<Business, CreateBusinessRequest> _createMutator;
    private readonly IRestUpdateMutator<Business, UpdateBusinessRequest> _updateMutator;
    private readonly IRestDeleteMutator<Business> _deleteMutator;

    public BusinessService(ServiceBookingDbContext db)
        : this(
            db,
            new IRestCreateValidator<Business, CreateBusinessRequest>[]
            {
                new BusinessStandardCreateValidator(),
            },
            new IRestUpdateValidator<Business, UpdateBusinessRequest>[]
            {
                new BusinessStandardUpdateValidator(),
            },
            Array.Empty<IRestDeleteValidator<Business>>(),
            new BusinessDefaultCreateMutator(db),
            new BusinessDefaultUpdateMutator(db),
            new BusinessDefaultDeleteMutator(db))
    {
    }

    public BusinessService(
        ServiceBookingDbContext db,
        IEnumerable<IRestCreateValidator<Business, CreateBusinessRequest>> createValidators,
        IEnumerable<IRestUpdateValidator<Business, UpdateBusinessRequest>> updateValidators,
        IEnumerable<IRestDeleteValidator<Business>> deleteValidators,
        IRestCreateMutator<Business, CreateBusinessRequest> createMutator,
        IRestUpdateMutator<Business, UpdateBusinessRequest> updateMutator,
        IRestDeleteMutator<Business> deleteMutator)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(createValidators);
        ArgumentNullException.ThrowIfNull(updateValidators);
        ArgumentNullException.ThrowIfNull(deleteValidators);
        ArgumentNullException.ThrowIfNull(createMutator);
        ArgumentNullException.ThrowIfNull(updateMutator);
        ArgumentNullException.ThrowIfNull(deleteMutator);

        _db = db;
        _createValidators = createValidators.ToArray();
        _updateValidators = updateValidators.ToArray();
        _deleteValidators = deleteValidators.ToArray();
        _createMutator = createMutator;
        _updateMutator = updateMutator;
        _deleteMutator = deleteMutator;
    }

    public async Task<ListBusinessResult> ListAsync(
        ListBusinessRequest request,
        Func<IQueryable<Business>, IQueryable<Business>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var page = NormalizePage(request.Page);
        var pageSize = NormalizePageSize(request.PageSize);
        IQueryable<Business> query = _db.Businesses.AsNoTracking();
        query = authorizeQuery(query);
        query = ApplyFilters(query, request.Filters);
        var totalCount = await query.CountAsync(cancellationToken);
        var entities = await ApplySort(query, request.Sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new ListBusinessResult
        {
            Items = entities.Select(ToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<Business?> GetAsync(
        Guid id,
        bool asNoTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<Business> query = _db.Businesses;
        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<BusinessLookupDto>> LookupAsync(
        LookupBusinessRequest request,
        Func<IQueryable<Business>, IQueryable<Business>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.Businesses.AsNoTracking();
        query = authorizeQuery(query);
        if (normalizedQuery.Length > 0)
        {
            query = query.Where(item => item.NameSearch.Contains(normalizedQuery));
        }
        query = query.OrderBy(item => item.Name);

        return await query
            .Take(take)
            .Select(item => new BusinessLookupDto
            {
                Value = item.Id.ToString(),
                Label = item.Name ?? string.Empty,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BusinessSuggestionDto>> SuggestAsync(
        string field,
        SuggestBusinessRequest request,
        Func<IQueryable<Business>, IQueryable<Business>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.Businesses.AsNoTracking();
        query = authorizeQuery(query);
        switch (NormalizeField(field))
        {
            case "name":
                return await query
                    .Where(item => item.Name != null)
                    .Where(item => normalizedQuery.Length == 0 || item.NameSearch.Contains(normalizedQuery))
                    .Select(item => item.Name!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Take(take)
                    .Select(value => new BusinessSuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            case "slug":
                return await query
                    .Where(item => item.Slug != null)
                    .Where(item => normalizedQuery.Length == 0 || item.SlugSearch.Contains(normalizedQuery))
                    .Select(item => item.Slug!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Take(take)
                    .Select(value => new BusinessSuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            case "timezoneid":
                return await query
                    .Where(item => item.TimeZoneId != null)
                    .Where(item => normalizedQuery.Length == 0 || item.TimeZoneIdSearch.Contains(normalizedQuery))
                    .Select(item => item.TimeZoneId!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Take(take)
                    .Select(value => new BusinessSuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            default:
                break;
        }

        return Array.Empty<BusinessSuggestionDto>();
    }

    public async Task<IReadOnlyList<BusinessOptionDto>> OptionsAsync(
        string field,
        Func<IQueryable<Business>, IQueryable<Business>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var query = _db.Businesses.AsNoTracking();
        query = authorizeQuery(query);
        switch (NormalizeField(field))
        {
            default:
                break;
        }

        return Array.Empty<BusinessOptionDto>();
    }

    public async Task<RestCrudValidationResult> ValidateCreateAsync(
        CreateBusinessRequest request,
        Guid? currentUserId,
        Guid? currentAuditPositionId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var context = new RestCrudMutationContext(currentUserId, currentAuditPositionId);
        foreach (var validator in _createValidators)
        {
            var result = await validator.ValidateAsync(request, context, cancellationToken);
            if (!result.IsValid)
            {
                return result;
            }
        }

        return RestCrudValidationResult.Valid;
    }

    public async Task<RestCrudValidationResult> ValidateUpdateAsync(
        Business entity,
        UpdateBusinessRequest request,
        Guid? currentUserId,
        Guid? currentAuditPositionId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(request);
        var context = new RestCrudMutationContext(currentUserId, currentAuditPositionId);
        foreach (var validator in _updateValidators)
        {
            var result = await validator.ValidateAsync(entity, request, context, cancellationToken);
            if (!result.IsValid)
            {
                return result;
            }
        }

        return RestCrudValidationResult.Valid;
    }

    public async Task<RestCrudValidationResult> ValidateDeleteAsync(
        Business entity,
        Guid? currentUserId,
        Guid? currentAuditPositionId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var context = new RestCrudMutationContext(currentUserId, currentAuditPositionId);
        foreach (var validator in _deleteValidators)
        {
            var result = await validator.ValidateAsync(entity, context, cancellationToken);
            if (!result.IsValid)
            {
                return result;
            }
        }

        return RestCrudValidationResult.Valid;
    }

    public async Task<Business> CreateAsync(
        CreateBusinessRequest request,
        Guid? currentUserId,
        Guid? currentAuditPositionId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var context = new RestCrudMutationContext(currentUserId, currentAuditPositionId);
        var entity = await _createMutator.MutateAsync(request, context, cancellationToken);
        ArgumentNullException.ThrowIfNull(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return entity;
    }

    public async Task<Business> UpdateAsync(
        Business entity,
        UpdateBusinessRequest request,
        Guid? currentUserId,
        Guid? currentAuditPositionId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(request);
        var context = new RestCrudMutationContext(currentUserId, currentAuditPositionId);
        entity = await _updateMutator.MutateAsync(entity, request, context, cancellationToken);
        ArgumentNullException.ThrowIfNull(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return entity;
    }

    public async Task DeleteAsync(
        Business entity,
        Guid? currentUserId,
        Guid? currentAuditPositionId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var context = new RestCrudMutationContext(currentUserId, currentAuditPositionId);
        await _deleteMutator.MutateAsync(entity, context, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetMutationWarningsAsync(
        Business entity,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return Array.Empty<string>();
    }

    public BusinessDto ToDto(Business entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return new BusinessDto
        {
            Id = entity.Id,
            OwnerAccountId = entity.OwnerAccountId,
            Name = entity.Name,
            Slug = entity.Slug,
            TimeZoneId = entity.TimeZoneId,
        };
    }

    private static IQueryable<Business> ApplyFilters(
        IQueryable<Business> query,
        IReadOnlyList<ListBusinessFilter>? filters)
    {
        if (filters is null || filters.Count == 0)
        {
            return query;
        }

        foreach (var filter in filters)
        {
            if (!HasMeaningfulFilter(filter))
            {
                continue;
            }

            var queryBeforeFilter = query;
            var filterOperator = NormalizeOperator(filter.Operator);
            var normalizedFilterValue = NormalizeSearchValue(filter.Value);
            switch (NormalizeField(filter.Field))
            {
            case "name":
                if (normalizedFilterValue.Length == 0)
                {
                    break;
                }
                query = filterOperator switch
                {
                    "equals" => query.Where(item => item.NameSearch == normalizedFilterValue),
                    "startsWith" => query.Where(item => item.NameSearch.StartsWith(normalizedFilterValue)),
                    _ => query.Where(item => item.NameSearch.Contains(normalizedFilterValue)),
                };
                break;
            case "slug":
                if (normalizedFilterValue.Length == 0)
                {
                    break;
                }
                query = filterOperator switch
                {
                    "equals" => query.Where(item => item.SlugSearch == normalizedFilterValue),
                    "startsWith" => query.Where(item => item.SlugSearch.StartsWith(normalizedFilterValue)),
                    _ => query.Where(item => item.SlugSearch.Contains(normalizedFilterValue)),
                };
                break;
            case "timezoneid":
                if (normalizedFilterValue.Length == 0)
                {
                    break;
                }
                query = filterOperator switch
                {
                    "equals" => query.Where(item => item.TimeZoneIdSearch == normalizedFilterValue),
                    "startsWith" => query.Where(item => item.TimeZoneIdSearch.StartsWith(normalizedFilterValue)),
                    _ => query.Where(item => item.TimeZoneIdSearch.Contains(normalizedFilterValue)),
                };
                break;
            case "id":
            {
                if (Guid.TryParse(filter.Value, out var parsedGuid))
                {
                    query = query.Where(item => item.Id == parsedGuid);
                }
                break;
            }
            case "owneraccountid":
            {
                if (Guid.TryParse(filter.Value, out var parsedGuid))
                {
                    query = query.Where(item => item.OwnerAccountId == parsedGuid);
                }
                break;
            }
            default:
                break;
            }

            if (ReferenceEquals(query, queryBeforeFilter))
            {
                return query.Where(item => false);
            }
        }

        return query;
    }

    private static IOrderedQueryable<Business> ApplySort(
        IQueryable<Business> query,
        IReadOnlyList<ListBusinessSort>? sortItems)
    {
        IOrderedQueryable<Business>? ordered = null;

        foreach (var sort in sortItems ?? Array.Empty<ListBusinessSort>())
        {
            if (string.IsNullOrWhiteSpace(sort.Field))
            {
                continue;
            }

            var orderedBeforeSort = ordered;
            var descending = string.Equals(sort.Direction, "desc", StringComparison.OrdinalIgnoreCase);
            switch (NormalizeField(sort.Field))
            {
            case "id":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.Id) : query.OrderBy(item => item.Id))
                    : (descending ? ordered.ThenByDescending(item => item.Id) : ordered.ThenBy(item => item.Id));
                break;
            case "owneraccountid":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.OwnerAccountId) : query.OrderBy(item => item.OwnerAccountId))
                    : (descending ? ordered.ThenByDescending(item => item.OwnerAccountId) : ordered.ThenBy(item => item.OwnerAccountId));
                break;
            case "name":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.Name) : query.OrderBy(item => item.Name))
                    : (descending ? ordered.ThenByDescending(item => item.Name) : ordered.ThenBy(item => item.Name));
                break;
            case "slug":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.Slug) : query.OrderBy(item => item.Slug))
                    : (descending ? ordered.ThenByDescending(item => item.Slug) : ordered.ThenBy(item => item.Slug));
                break;
            case "timezoneid":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.TimeZoneId) : query.OrderBy(item => item.TimeZoneId))
                    : (descending ? ordered.ThenByDescending(item => item.TimeZoneId) : ordered.ThenBy(item => item.TimeZoneId));
                break;
            default:
                break;
            }

            if (ReferenceEquals(ordered, orderedBeforeSort))
            {
                return query.Where(item => false).OrderBy(item => 0);
            }
        }

        return ordered ?? query.OrderBy(item => item.Id);
    }

    private static int NormalizePage(int value)
    {
        return value < 1 ? 1 : value;
    }

    private static int NormalizePageSize(int value)
    {
        return Math.Clamp(value, 1, MaxPageSize);
    }

    private static bool HasMeaningfulFilter(ListBusinessFilter filter)
    {
        return !string.IsNullOrWhiteSpace(filter.Value)
            || filter.Values?.Any(value => !string.IsNullOrWhiteSpace(value)) == true;
    }

    private static string NormalizeField(string? value)
    {
        return value?.Trim().Replace("_", string.Empty, StringComparison.Ordinal).ToLowerInvariant()
            ?? string.Empty;
    }

    private static string NormalizeOperator(string? value)
    {
        var normalized = value?.Trim().Replace("_", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
        return normalized switch
        {
            "equals" => "equals",
            "in" => "in",
            "startswith" => "startsWith",
            _ => "contains",
        };
    }

    private static string NormalizeSearchValue(string? value)
    {
        return value?.Trim().ToUpperInvariant() ?? string.Empty;
    }


}
