#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Api.Customization;
using Demo.ServiceBooking.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Demo.ServiceBooking.Api.Services;

public sealed class BookingSlotService
{
    private const int MaxPageSize = 100;
    private const int MaxSuggestionCount = 20;
    private readonly ServiceBookingDbContext _db;
    private readonly IReadOnlyList<IRestCreateValidator<BookingSlot, CreateBookingSlotRequest>> _createValidators;
    private readonly IReadOnlyList<IRestUpdateValidator<BookingSlot, UpdateBookingSlotRequest>> _updateValidators;
    private readonly IReadOnlyList<IRestDeleteValidator<BookingSlot>> _deleteValidators;
    private readonly IRestCreateMutator<BookingSlot, CreateBookingSlotRequest> _createMutator;
    private readonly IRestUpdateMutator<BookingSlot, UpdateBookingSlotRequest> _updateMutator;
    private readonly IRestDeleteMutator<BookingSlot> _deleteMutator;

    public BookingSlotService(ServiceBookingDbContext db)
        : this(
            db,
            new IRestCreateValidator<BookingSlot, CreateBookingSlotRequest>[]
            {
                new BookingSlotStandardCreateValidator(),
            },
            new IRestUpdateValidator<BookingSlot, UpdateBookingSlotRequest>[]
            {
                new BookingSlotStandardUpdateValidator(),
            },
            Array.Empty<IRestDeleteValidator<BookingSlot>>(),
            new BookingSlotDefaultCreateMutator(db),
            new BookingSlotDefaultUpdateMutator(db),
            new BookingSlotDefaultDeleteMutator(db))
    {
    }

    public BookingSlotService(
        ServiceBookingDbContext db,
        IEnumerable<IRestCreateValidator<BookingSlot, CreateBookingSlotRequest>> createValidators,
        IEnumerable<IRestUpdateValidator<BookingSlot, UpdateBookingSlotRequest>> updateValidators,
        IEnumerable<IRestDeleteValidator<BookingSlot>> deleteValidators,
        IRestCreateMutator<BookingSlot, CreateBookingSlotRequest> createMutator,
        IRestUpdateMutator<BookingSlot, UpdateBookingSlotRequest> updateMutator,
        IRestDeleteMutator<BookingSlot> deleteMutator)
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

    public async Task<ListBookingSlotResult> ListAsync(
        ListBookingSlotRequest request,
        Func<IQueryable<BookingSlot>, IQueryable<BookingSlot>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var page = NormalizePage(request.Page);
        var pageSize = NormalizePageSize(request.PageSize);
        IQueryable<BookingSlot> query = _db.BookingSlots.AsNoTracking();
        query = authorizeQuery(query);
        query = ApplyFilters(query, request.Filters);
        var totalCount = await query.CountAsync(cancellationToken);
        var entities = await ApplySort(query, request.Sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new ListBookingSlotResult
        {
            Items = entities.Select(ToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<BookingSlot?> GetAsync(
        Guid id,
        bool asNoTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<BookingSlot> query = _db.BookingSlots;
        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingSlotLookupDto>> LookupAsync(
        LookupBookingSlotRequest request,
        Func<IQueryable<BookingSlot>, IQueryable<BookingSlot>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.BookingSlots.AsNoTracking();
        query = authorizeQuery(query);
        if (normalizedQuery.Length > 0)
        {
            query = query.Where(item => item.ModeSearch.Contains(normalizedQuery));
        }
        query = query.OrderBy(item => item.Mode);

        return await query
            .Take(take)
            .Select(item => new BookingSlotLookupDto
            {
                Value = item.Id.ToString(),
                Label = item.Mode,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BookingSlotSuggestionDto>> SuggestAsync(
        string field,
        SuggestBookingSlotRequest request,
        Func<IQueryable<BookingSlot>, IQueryable<BookingSlot>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.BookingSlots.AsNoTracking();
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
                    .Select(value => new BookingSlotSuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            default:
                break;
        }

        return Array.Empty<BookingSlotSuggestionDto>();
    }

    public async Task<IReadOnlyList<BookingSlotOptionDto>> OptionsAsync(
        string field,
        Func<IQueryable<BookingSlot>, IQueryable<BookingSlot>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var query = _db.BookingSlots.AsNoTracking();
        query = authorizeQuery(query);
        switch (NormalizeField(field))
        {
            default:
                break;
        }

        return Array.Empty<BookingSlotOptionDto>();
    }

    public async Task<RestCrudValidationResult> ValidateCreateAsync(
        CreateBookingSlotRequest request,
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
        BookingSlot entity,
        UpdateBookingSlotRequest request,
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
        BookingSlot entity,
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

    public async Task<BookingSlot> CreateAsync(
        CreateBookingSlotRequest request,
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

    public async Task<BookingSlot> UpdateAsync(
        BookingSlot entity,
        UpdateBookingSlotRequest request,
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
        BookingSlot entity,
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
        BookingSlot entity,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return Array.Empty<string>();
    }

    public BookingSlotDto ToDto(BookingSlot entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return new BookingSlotDto
        {
            Id = entity.Id,
            BusinessId = entity.BusinessId,
            StartsAtUtc = entity.StartsAtUtc,
            Capacity = entity.Capacity,
            Mode = entity.Mode,
            IsOpen = entity.IsOpen,
        };
    }

    private static IQueryable<BookingSlot> ApplyFilters(
        IQueryable<BookingSlot> query,
        IReadOnlyList<ListBookingSlotFilter>? filters)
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

    private static IOrderedQueryable<BookingSlot> ApplySort(
        IQueryable<BookingSlot> query,
        IReadOnlyList<ListBookingSlotSort>? sortItems)
    {
        IOrderedQueryable<BookingSlot>? ordered = null;

        foreach (var sort in sortItems ?? Array.Empty<ListBookingSlotSort>())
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
            case "startsatutc":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.StartsAtUtc) : query.OrderBy(item => item.StartsAtUtc))
                    : (descending ? ordered.ThenByDescending(item => item.StartsAtUtc) : ordered.ThenBy(item => item.StartsAtUtc));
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
            case "isopen":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.IsOpen) : query.OrderBy(item => item.IsOpen))
                    : (descending ? ordered.ThenByDescending(item => item.IsOpen) : ordered.ThenBy(item => item.IsOpen));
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

    private static bool HasMeaningfulFilter(ListBookingSlotFilter filter)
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
