#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Api.Customization;
using Demo.ServiceBooking.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Demo.ServiceBooking.Api.Services;

public sealed class WebhookDeliveryService
{
    private const int MaxPageSize = 100;
    private const int MaxSuggestionCount = 20;
    private readonly ServiceBookingDbContext _db;
    private readonly IReadOnlyList<IRestCreateValidator<WebhookDelivery, CreateWebhookDeliveryRequest>> _createValidators;
    private readonly IReadOnlyList<IRestUpdateValidator<WebhookDelivery, UpdateWebhookDeliveryRequest>> _updateValidators;
    private readonly IReadOnlyList<IRestDeleteValidator<WebhookDelivery>> _deleteValidators;
    private readonly IRestCreateMutator<WebhookDelivery, CreateWebhookDeliveryRequest> _createMutator;
    private readonly IRestUpdateMutator<WebhookDelivery, UpdateWebhookDeliveryRequest> _updateMutator;
    private readonly IRestDeleteMutator<WebhookDelivery> _deleteMutator;

    public WebhookDeliveryService(ServiceBookingDbContext db)
        : this(
            db,
            new IRestCreateValidator<WebhookDelivery, CreateWebhookDeliveryRequest>[]
            {
                new WebhookDeliveryStandardCreateValidator(),
            },
            new IRestUpdateValidator<WebhookDelivery, UpdateWebhookDeliveryRequest>[]
            {
                new WebhookDeliveryStandardUpdateValidator(),
            },
            Array.Empty<IRestDeleteValidator<WebhookDelivery>>(),
            new WebhookDeliveryDefaultCreateMutator(db),
            new WebhookDeliveryDefaultUpdateMutator(db),
            new WebhookDeliveryDefaultDeleteMutator(db))
    {
    }

    public WebhookDeliveryService(
        ServiceBookingDbContext db,
        IEnumerable<IRestCreateValidator<WebhookDelivery, CreateWebhookDeliveryRequest>> createValidators,
        IEnumerable<IRestUpdateValidator<WebhookDelivery, UpdateWebhookDeliveryRequest>> updateValidators,
        IEnumerable<IRestDeleteValidator<WebhookDelivery>> deleteValidators,
        IRestCreateMutator<WebhookDelivery, CreateWebhookDeliveryRequest> createMutator,
        IRestUpdateMutator<WebhookDelivery, UpdateWebhookDeliveryRequest> updateMutator,
        IRestDeleteMutator<WebhookDelivery> deleteMutator)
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

    public async Task<ListWebhookDeliveryResult> ListAsync(
        ListWebhookDeliveryRequest request,
        Func<IQueryable<WebhookDelivery>, IQueryable<WebhookDelivery>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var page = NormalizePage(request.Page);
        var pageSize = NormalizePageSize(request.PageSize);
        IQueryable<WebhookDelivery> query = _db.WebhookDeliveries.AsNoTracking();
        query = authorizeQuery(query);
        query = ApplyFilters(query, request.Filters);
        var totalCount = await query.CountAsync(cancellationToken);
        var entities = await ApplySort(query, request.Sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new ListWebhookDeliveryResult
        {
            Items = entities.Select(ToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<WebhookDelivery?> GetAsync(
        Guid id,
        bool asNoTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<WebhookDelivery> query = _db.WebhookDeliveries;
        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<WebhookDeliveryLookupDto>> LookupAsync(
        LookupWebhookDeliveryRequest request,
        Func<IQueryable<WebhookDelivery>, IQueryable<WebhookDelivery>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.WebhookDeliveries.AsNoTracking();
        query = authorizeQuery(query);
        if (normalizedQuery.Length > 0)
        {
            query = query.Where(item => item.EventTypeSearch.Contains(normalizedQuery));
        }
        query = query.OrderBy(item => item.EventType);

        return await query
            .Take(take)
            .Select(item => new WebhookDeliveryLookupDto
            {
                Value = item.Id.ToString(),
                Label = item.EventType,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WebhookDeliverySuggestionDto>> SuggestAsync(
        string field,
        SuggestWebhookDeliveryRequest request,
        Func<IQueryable<WebhookDelivery>, IQueryable<WebhookDelivery>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.WebhookDeliveries.AsNoTracking();
        query = authorizeQuery(query);
        switch (NormalizeField(field))
        {
            case "eventtype":
                return await query
                    .Where(item => item.EventType != null)
                    .Where(item => normalizedQuery.Length == 0 || item.EventTypeSearch.Contains(normalizedQuery))
                    .Select(item => item.EventType!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Take(take)
                    .Select(value => new WebhookDeliverySuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            case "status":
                return await query
                    .Where(item => item.Status != null)
                    .Where(item => normalizedQuery.Length == 0 || item.StatusSearch.Contains(normalizedQuery))
                    .Select(item => item.Status!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Take(take)
                    .Select(value => new WebhookDeliverySuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            case "payloadjson":
                return await query
                    .Where(item => item.PayloadJson != null)
                    .Where(item => normalizedQuery.Length == 0 || item.PayloadJsonSearch.Contains(normalizedQuery))
                    .Select(item => item.PayloadJson!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Take(take)
                    .Select(value => new WebhookDeliverySuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            default:
                break;
        }

        return Array.Empty<WebhookDeliverySuggestionDto>();
    }

    public async Task<IReadOnlyList<WebhookDeliveryOptionDto>> OptionsAsync(
        string field,
        Func<IQueryable<WebhookDelivery>, IQueryable<WebhookDelivery>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var query = _db.WebhookDeliveries.AsNoTracking();
        query = authorizeQuery(query);
        switch (NormalizeField(field))
        {
            case "status":
                return await query
                    .Where(item => item.Status != null)
                    .Select(item => item.Status!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Select(value => new WebhookDeliveryOptionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            default:
                break;
        }

        return Array.Empty<WebhookDeliveryOptionDto>();
    }

    public async Task<RestCrudValidationResult> ValidateCreateAsync(
        CreateWebhookDeliveryRequest request,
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
        WebhookDelivery entity,
        UpdateWebhookDeliveryRequest request,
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
        WebhookDelivery entity,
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

    public async Task<WebhookDelivery> CreateAsync(
        CreateWebhookDeliveryRequest request,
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

    public async Task<WebhookDelivery> UpdateAsync(
        WebhookDelivery entity,
        UpdateWebhookDeliveryRequest request,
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
        WebhookDelivery entity,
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
        WebhookDelivery entity,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return Array.Empty<string>();
    }

    public WebhookDeliveryDto ToDto(WebhookDelivery entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return new WebhookDeliveryDto
        {
            Id = entity.Id,
            BookingId = entity.BookingId,
            EventType = entity.EventType,
            Status = entity.Status,
            PayloadJson = entity.PayloadJson,
            Attempts = entity.Attempts,
            NextAttemptAtUtc = entity.NextAttemptAtUtc,
            CreatedAtUtc = entity.CreatedAtUtc,
        };
    }

    private static IQueryable<WebhookDelivery> ApplyFilters(
        IQueryable<WebhookDelivery> query,
        IReadOnlyList<ListWebhookDeliveryFilter>? filters)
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
            case "status":
            {
                var normalizedFilterValues = filter.Values
                    .Select(NormalizeSearchValue)
                    .Where(value => value.Length > 0)
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
                if (normalizedFilterValues.Count == 0)
                {
                    break;
                }
                query = query.Where(item => normalizedFilterValues.Contains(item.StatusSearch));
                break;
            }
            case "eventtype":
                if (normalizedFilterValue.Length == 0)
                {
                    break;
                }
                query = filterOperator switch
                {
                    "equals" => query.Where(item => item.EventTypeSearch == normalizedFilterValue),
                    "startsWith" => query.Where(item => item.EventTypeSearch.StartsWith(normalizedFilterValue)),
                    _ => query.Where(item => item.EventTypeSearch.Contains(normalizedFilterValue)),
                };
                break;
            case "payloadjson":
                if (normalizedFilterValue.Length == 0)
                {
                    break;
                }
                query = filterOperator switch
                {
                    "equals" => query.Where(item => item.PayloadJsonSearch == normalizedFilterValue),
                    "startsWith" => query.Where(item => item.PayloadJsonSearch.StartsWith(normalizedFilterValue)),
                    _ => query.Where(item => item.PayloadJsonSearch.Contains(normalizedFilterValue)),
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
            case "bookingid":
            {
                if (Guid.TryParse(filter.Value, out var parsedGuid))
                {
                    query = query.Where(item => item.BookingId == parsedGuid);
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

    private static IOrderedQueryable<WebhookDelivery> ApplySort(
        IQueryable<WebhookDelivery> query,
        IReadOnlyList<ListWebhookDeliverySort>? sortItems)
    {
        IOrderedQueryable<WebhookDelivery>? ordered = null;

        foreach (var sort in sortItems ?? Array.Empty<ListWebhookDeliverySort>())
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
            case "bookingid":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.BookingId) : query.OrderBy(item => item.BookingId))
                    : (descending ? ordered.ThenByDescending(item => item.BookingId) : ordered.ThenBy(item => item.BookingId));
                break;
            case "eventtype":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.EventType) : query.OrderBy(item => item.EventType))
                    : (descending ? ordered.ThenByDescending(item => item.EventType) : ordered.ThenBy(item => item.EventType));
                break;
            case "status":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.Status) : query.OrderBy(item => item.Status))
                    : (descending ? ordered.ThenByDescending(item => item.Status) : ordered.ThenBy(item => item.Status));
                break;
            case "payloadjson":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.PayloadJson) : query.OrderBy(item => item.PayloadJson))
                    : (descending ? ordered.ThenByDescending(item => item.PayloadJson) : ordered.ThenBy(item => item.PayloadJson));
                break;
            case "attempts":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.Attempts) : query.OrderBy(item => item.Attempts))
                    : (descending ? ordered.ThenByDescending(item => item.Attempts) : ordered.ThenBy(item => item.Attempts));
                break;
            case "nextattemptatutc":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.NextAttemptAtUtc) : query.OrderBy(item => item.NextAttemptAtUtc))
                    : (descending ? ordered.ThenByDescending(item => item.NextAttemptAtUtc) : ordered.ThenBy(item => item.NextAttemptAtUtc));
                break;
            case "createdatutc":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.CreatedAtUtc) : query.OrderBy(item => item.CreatedAtUtc))
                    : (descending ? ordered.ThenByDescending(item => item.CreatedAtUtc) : ordered.ThenBy(item => item.CreatedAtUtc));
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

    private static bool HasMeaningfulFilter(ListWebhookDeliveryFilter filter)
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
