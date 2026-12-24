#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Api.Customization;
using Demo.ServiceBooking.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Demo.ServiceBooking.Api.Services;

public sealed class BookingService
{
    private const int MaxPageSize = 100;
    private const int MaxSuggestionCount = 20;
    private readonly ServiceBookingDbContext _db;
    private readonly IReadOnlyList<IRestCreateValidator<Booking, CreateBookingRequest>> _createValidators;
    private readonly IReadOnlyList<IRestUpdateValidator<Booking, UpdateBookingRequest>> _updateValidators;
    private readonly IReadOnlyList<IRestDeleteValidator<Booking>> _deleteValidators;
    private readonly IRestCreateMutator<Booking, CreateBookingRequest> _createMutator;
    private readonly IRestUpdateMutator<Booking, UpdateBookingRequest> _updateMutator;
    private readonly IRestDeleteMutator<Booking> _deleteMutator;

    public BookingService(ServiceBookingDbContext db)
        : this(
            db,
            new IRestCreateValidator<Booking, CreateBookingRequest>[]
            {
                new BookingStandardCreateValidator(),
            },
            new IRestUpdateValidator<Booking, UpdateBookingRequest>[]
            {
                new BookingStandardUpdateValidator(),
            },
            Array.Empty<IRestDeleteValidator<Booking>>(),
            new BookingDefaultCreateMutator(db),
            new BookingDefaultUpdateMutator(db),
            new BookingDefaultDeleteMutator(db))
    {
    }

    public BookingService(
        ServiceBookingDbContext db,
        IEnumerable<IRestCreateValidator<Booking, CreateBookingRequest>> createValidators,
        IEnumerable<IRestUpdateValidator<Booking, UpdateBookingRequest>> updateValidators,
        IEnumerable<IRestDeleteValidator<Booking>> deleteValidators,
        IRestCreateMutator<Booking, CreateBookingRequest> createMutator,
        IRestUpdateMutator<Booking, UpdateBookingRequest> updateMutator,
        IRestDeleteMutator<Booking> deleteMutator)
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

    public async Task<ListBookingResult> ListAsync(
        ListBookingRequest request,
        Func<IQueryable<Booking>, IQueryable<Booking>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var page = NormalizePage(request.Page);
        var pageSize = NormalizePageSize(request.PageSize);
        IQueryable<Booking> query = _db.Bookings.AsNoTracking();
        query = authorizeQuery(query);
        query = ApplyFilters(query, request.Filters);
        var totalCount = await query.CountAsync(cancellationToken);
        var entities = await ApplySort(query, request.Sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new ListBookingResult
        {
            Items = entities.Select(ToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<Booking?> GetAsync(
        Guid id,
        bool asNoTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<Booking> query = _db.Bookings;
        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingLookupDto>> LookupAsync(
        LookupBookingRequest request,
        Func<IQueryable<Booking>, IQueryable<Booking>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.Bookings.AsNoTracking();
        query = authorizeQuery(query);
        if (normalizedQuery.Length > 0)
        {
            query = query.Where(item => item.StatusSearch.Contains(normalizedQuery));
        }
        query = query.OrderBy(item => item.Status);

        return await query
            .Take(take)
            .Select(item => new BookingLookupDto
            {
                Value = item.Id.ToString(),
                Label = item.Status,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BookingSuggestionDto>> SuggestAsync(
        string field,
        SuggestBookingRequest request,
        Func<IQueryable<Booking>, IQueryable<Booking>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.Bookings.AsNoTracking();
        query = authorizeQuery(query);
        switch (NormalizeField(field))
        {
            case "status":
                return await query
                    .Where(item => item.Status != null)
                    .Where(item => normalizedQuery.Length == 0 || item.StatusSearch.Contains(normalizedQuery))
                    .Select(item => item.Status!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Take(take)
                    .Select(value => new BookingSuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            default:
                break;
        }

        return Array.Empty<BookingSuggestionDto>();
    }

    public async Task<IReadOnlyList<BookingOptionDto>> OptionsAsync(
        string field,
        Func<IQueryable<Booking>, IQueryable<Booking>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var query = _db.Bookings.AsNoTracking();
        query = authorizeQuery(query);
        switch (NormalizeField(field))
        {
            case "status":
                return await query
                    .Where(item => item.Status != null)
                    .Select(item => item.Status!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Select(value => new BookingOptionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            default:
                break;
        }

        return Array.Empty<BookingOptionDto>();
    }

    public async Task<RestCrudValidationResult> ValidateCreateAsync(
        CreateBookingRequest request,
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
        Booking entity,
        UpdateBookingRequest request,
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
        Booking entity,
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

    public async Task<Booking> CreateAsync(
        CreateBookingRequest request,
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

    public async Task<Booking> UpdateAsync(
        Booking entity,
        UpdateBookingRequest request,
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
        Booking entity,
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
        Booking entity,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return Array.Empty<string>();
    }

    public BookingDto ToDto(Booking entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return new BookingDto
        {
            Id = entity.Id,
            SlotId = entity.SlotId,
            ClientAccountId = entity.ClientAccountId,
            Status = entity.Status,
            CreatedAtUtc = entity.CreatedAtUtc,
            CancelledAtUtc = entity.CancelledAtUtc,
        };
    }

    private static IQueryable<Booking> ApplyFilters(
        IQueryable<Booking> query,
        IReadOnlyList<ListBookingFilter>? filters)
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
            case "id":
            {
                if (Guid.TryParse(filter.Value, out var parsedGuid))
                {
                    query = query.Where(item => item.Id == parsedGuid);
                }
                break;
            }
            case "slotid":
            {
                if (Guid.TryParse(filter.Value, out var parsedGuid))
                {
                    query = query.Where(item => item.SlotId == parsedGuid);
                }
                break;
            }
            case "clientaccountid":
            {
                if (Guid.TryParse(filter.Value, out var parsedGuid))
                {
                    query = query.Where(item => item.ClientAccountId == parsedGuid);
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

    private static IOrderedQueryable<Booking> ApplySort(
        IQueryable<Booking> query,
        IReadOnlyList<ListBookingSort>? sortItems)
    {
        IOrderedQueryable<Booking>? ordered = null;

        foreach (var sort in sortItems ?? Array.Empty<ListBookingSort>())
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
            case "slotid":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.SlotId) : query.OrderBy(item => item.SlotId))
                    : (descending ? ordered.ThenByDescending(item => item.SlotId) : ordered.ThenBy(item => item.SlotId));
                break;
            case "clientaccountid":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.ClientAccountId) : query.OrderBy(item => item.ClientAccountId))
                    : (descending ? ordered.ThenByDescending(item => item.ClientAccountId) : ordered.ThenBy(item => item.ClientAccountId));
                break;
            case "status":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.Status) : query.OrderBy(item => item.Status))
                    : (descending ? ordered.ThenByDescending(item => item.Status) : ordered.ThenBy(item => item.Status));
                break;
            case "createdatutc":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.CreatedAtUtc) : query.OrderBy(item => item.CreatedAtUtc))
                    : (descending ? ordered.ThenByDescending(item => item.CreatedAtUtc) : ordered.ThenBy(item => item.CreatedAtUtc));
                break;
            case "cancelledatutc":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.CancelledAtUtc) : query.OrderBy(item => item.CancelledAtUtc))
                    : (descending ? ordered.ThenByDescending(item => item.CancelledAtUtc) : ordered.ThenBy(item => item.CancelledAtUtc));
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

    private static bool HasMeaningfulFilter(ListBookingFilter filter)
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
