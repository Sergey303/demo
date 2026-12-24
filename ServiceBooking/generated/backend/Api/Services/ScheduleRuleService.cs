#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Api.Customization;
using Demo.ServiceBooking.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Demo.ServiceBooking.Api.Services;

public sealed class ScheduleRuleService
{
    private const int MaxPageSize = 100;
    private const int MaxSuggestionCount = 20;
    private readonly ServiceBookingDbContext _db;
    private readonly IReadOnlyList<IRestCreateValidator<ScheduleRule, CreateScheduleRuleRequest>> _createValidators;
    private readonly IReadOnlyList<IRestUpdateValidator<ScheduleRule, UpdateScheduleRuleRequest>> _updateValidators;
    private readonly IReadOnlyList<IRestDeleteValidator<ScheduleRule>> _deleteValidators;
    private readonly IRestCreateMutator<ScheduleRule, CreateScheduleRuleRequest> _createMutator;
    private readonly IRestUpdateMutator<ScheduleRule, UpdateScheduleRuleRequest> _updateMutator;
    private readonly IRestDeleteMutator<ScheduleRule> _deleteMutator;

    public ScheduleRuleService(ServiceBookingDbContext db)
        : this(
            db,
            new IRestCreateValidator<ScheduleRule, CreateScheduleRuleRequest>[]
            {
                new ScheduleRuleStandardCreateValidator(),
            },
            new IRestUpdateValidator<ScheduleRule, UpdateScheduleRuleRequest>[]
            {
                new ScheduleRuleStandardUpdateValidator(),
            },
            Array.Empty<IRestDeleteValidator<ScheduleRule>>(),
            new ScheduleRuleDefaultCreateMutator(db),
            new ScheduleRuleDefaultUpdateMutator(db),
            new ScheduleRuleDefaultDeleteMutator(db))
    {
    }

    public ScheduleRuleService(
        ServiceBookingDbContext db,
        IEnumerable<IRestCreateValidator<ScheduleRule, CreateScheduleRuleRequest>> createValidators,
        IEnumerable<IRestUpdateValidator<ScheduleRule, UpdateScheduleRuleRequest>> updateValidators,
        IEnumerable<IRestDeleteValidator<ScheduleRule>> deleteValidators,
        IRestCreateMutator<ScheduleRule, CreateScheduleRuleRequest> createMutator,
        IRestUpdateMutator<ScheduleRule, UpdateScheduleRuleRequest> updateMutator,
        IRestDeleteMutator<ScheduleRule> deleteMutator)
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

    public async Task<ListScheduleRuleResult> ListAsync(
        ListScheduleRuleRequest request,
        Func<IQueryable<ScheduleRule>, IQueryable<ScheduleRule>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var page = NormalizePage(request.Page);
        var pageSize = NormalizePageSize(request.PageSize);
        IQueryable<ScheduleRule> query = _db.ScheduleRules.AsNoTracking();
        query = authorizeQuery(query);
        query = ApplyFilters(query, request.Filters);
        var totalCount = await query.CountAsync(cancellationToken);
        var entities = await ApplySort(query, request.Sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new ListScheduleRuleResult
        {
            Items = entities.Select(ToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<ScheduleRule?> GetAsync(
        Guid id,
        bool asNoTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<ScheduleRule> query = _db.ScheduleRules;
        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<ScheduleRuleLookupDto>> LookupAsync(
        LookupScheduleRuleRequest request,
        Func<IQueryable<ScheduleRule>, IQueryable<ScheduleRule>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.ScheduleRules.AsNoTracking();
        query = authorizeQuery(query);
        if (normalizedQuery.Length > 0)
        {
            query = query.Where(item => item.ModeSearch.Contains(normalizedQuery));
        }
        query = query.OrderBy(item => item.Mode);

        return await query
            .Take(take)
            .Select(item => new ScheduleRuleLookupDto
            {
                Value = item.Id.ToString(),
                Label = item.Mode,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ScheduleRuleSuggestionDto>> SuggestAsync(
        string field,
        SuggestScheduleRuleRequest request,
        Func<IQueryable<ScheduleRule>, IQueryable<ScheduleRule>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.ScheduleRules.AsNoTracking();
        query = authorizeQuery(query);
        switch (NormalizeField(field))
        {
            case "mode":
                return await query
                    .Where(item => item.Mode != null)
                    .Where(item => normalizedQuery.Length == 0 || item.ModeSearch.Contains(normalizedQuery))
                    .Select(item => item.Mode!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Take(take)
                    .Select(value => new ScheduleRuleSuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            default:
                break;
        }

        return Array.Empty<ScheduleRuleSuggestionDto>();
    }

    public async Task<IReadOnlyList<ScheduleRuleOptionDto>> OptionsAsync(
        string field,
        Func<IQueryable<ScheduleRule>, IQueryable<ScheduleRule>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var query = _db.ScheduleRules.AsNoTracking();
        query = authorizeQuery(query);
        switch (NormalizeField(field))
        {
            default:
                break;
        }

        return Array.Empty<ScheduleRuleOptionDto>();
    }

    public async Task<RestCrudValidationResult> ValidateCreateAsync(
        CreateScheduleRuleRequest request,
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
        ScheduleRule entity,
        UpdateScheduleRuleRequest request,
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
        ScheduleRule entity,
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

    public async Task<ScheduleRule> CreateAsync(
        CreateScheduleRuleRequest request,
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

    public async Task<ScheduleRule> UpdateAsync(
        ScheduleRule entity,
        UpdateScheduleRuleRequest request,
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
        ScheduleRule entity,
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
        ScheduleRule entity,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return Array.Empty<string>();
    }

    public ScheduleRuleDto ToDto(ScheduleRule entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return new ScheduleRuleDto
        {
            Id = entity.Id,
            BusinessId = entity.BusinessId,
            Weekday = entity.Weekday,
            StartMinute = entity.StartMinute,
            EndMinute = entity.EndMinute,
            Capacity = entity.Capacity,
            Mode = entity.Mode,
        };
    }

    private static IQueryable<ScheduleRule> ApplyFilters(
        IQueryable<ScheduleRule> query,
        IReadOnlyList<ListScheduleRuleFilter>? filters)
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
            case "mode":
                if (normalizedFilterValue.Length == 0)
                {
                    break;
                }
                query = filterOperator switch
                {
                    "equals" => query.Where(item => item.ModeSearch == normalizedFilterValue),
                    "startsWith" => query.Where(item => item.ModeSearch.StartsWith(normalizedFilterValue)),
                    _ => query.Where(item => item.ModeSearch.Contains(normalizedFilterValue)),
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
            case "businessid":
            {
                if (Guid.TryParse(filter.Value, out var parsedGuid))
                {
                    query = query.Where(item => item.BusinessId == parsedGuid);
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

    private static IOrderedQueryable<ScheduleRule> ApplySort(
        IQueryable<ScheduleRule> query,
        IReadOnlyList<ListScheduleRuleSort>? sortItems)
    {
        IOrderedQueryable<ScheduleRule>? ordered = null;

        foreach (var sort in sortItems ?? Array.Empty<ListScheduleRuleSort>())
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
            case "businessid":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.BusinessId) : query.OrderBy(item => item.BusinessId))
                    : (descending ? ordered.ThenByDescending(item => item.BusinessId) : ordered.ThenBy(item => item.BusinessId));
                break;
            case "weekday":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.Weekday) : query.OrderBy(item => item.Weekday))
                    : (descending ? ordered.ThenByDescending(item => item.Weekday) : ordered.ThenBy(item => item.Weekday));
                break;
            case "startminute":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.StartMinute) : query.OrderBy(item => item.StartMinute))
                    : (descending ? ordered.ThenByDescending(item => item.StartMinute) : ordered.ThenBy(item => item.StartMinute));
                break;
            case "endminute":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.EndMinute) : query.OrderBy(item => item.EndMinute))
                    : (descending ? ordered.ThenByDescending(item => item.EndMinute) : ordered.ThenBy(item => item.EndMinute));
                break;
            case "capacity":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.Capacity) : query.OrderBy(item => item.Capacity))
                    : (descending ? ordered.ThenByDescending(item => item.Capacity) : ordered.ThenBy(item => item.Capacity));
                break;
            case "mode":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.Mode) : query.OrderBy(item => item.Mode))
                    : (descending ? ordered.ThenByDescending(item => item.Mode) : ordered.ThenBy(item => item.Mode));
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

    private static bool HasMeaningfulFilter(ListScheduleRuleFilter filter)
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
