#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Api.Customization;
using Demo.ServiceBooking.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Demo.ServiceBooking.Api.Services;

public sealed class BookingAccountService
{
    private const int MaxPageSize = 100;
    private const int MaxSuggestionCount = 20;
    private readonly ServiceBookingDbContext _db;
    private readonly IReadOnlyList<IRestCreateValidator<BookingAccount, CreateBookingAccountRequest>> _createValidators;
    private readonly IReadOnlyList<IRestUpdateValidator<BookingAccount, UpdateBookingAccountRequest>> _updateValidators;
    private readonly IReadOnlyList<IRestDeleteValidator<BookingAccount>> _deleteValidators;
    private readonly IRestCreateMutator<BookingAccount, CreateBookingAccountRequest> _createMutator;
    private readonly IRestUpdateMutator<BookingAccount, UpdateBookingAccountRequest> _updateMutator;
    private readonly IRestDeleteMutator<BookingAccount> _deleteMutator;

    public BookingAccountService(ServiceBookingDbContext db)
        : this(
            db,
            new IRestCreateValidator<BookingAccount, CreateBookingAccountRequest>[]
            {
                new BookingAccountStandardCreateValidator(),
            },
            new IRestUpdateValidator<BookingAccount, UpdateBookingAccountRequest>[]
            {
                new BookingAccountStandardUpdateValidator(),
            },
            Array.Empty<IRestDeleteValidator<BookingAccount>>(),
            new BookingAccountDefaultCreateMutator(db),
            new BookingAccountDefaultUpdateMutator(db),
            new BookingAccountDefaultDeleteMutator(db))
    {
    }

    public BookingAccountService(
        ServiceBookingDbContext db,
        IEnumerable<IRestCreateValidator<BookingAccount, CreateBookingAccountRequest>> createValidators,
        IEnumerable<IRestUpdateValidator<BookingAccount, UpdateBookingAccountRequest>> updateValidators,
        IEnumerable<IRestDeleteValidator<BookingAccount>> deleteValidators,
        IRestCreateMutator<BookingAccount, CreateBookingAccountRequest> createMutator,
        IRestUpdateMutator<BookingAccount, UpdateBookingAccountRequest> updateMutator,
        IRestDeleteMutator<BookingAccount> deleteMutator)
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

    public async Task<ListBookingAccountResult> ListAsync(
        ListBookingAccountRequest request,
        Func<IQueryable<BookingAccount>, IQueryable<BookingAccount>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var page = NormalizePage(request.Page);
        var pageSize = NormalizePageSize(request.PageSize);
        IQueryable<BookingAccount> query = _db.BookingAccounts.AsNoTracking();
        query = authorizeQuery(query);
        query = ApplyFilters(query, request.Filters);
        var totalCount = await query.CountAsync(cancellationToken);
        var entities = await ApplySort(query, request.Sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new ListBookingAccountResult
        {
            Items = entities.Select(ToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<BookingAccount?> GetAsync(
        Guid id,
        bool asNoTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<BookingAccount> query = _db.BookingAccounts;
        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingAccountLookupDto>> LookupAsync(
        LookupBookingAccountRequest request,
        Func<IQueryable<BookingAccount>, IQueryable<BookingAccount>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.BookingAccounts.AsNoTracking();
        query = authorizeQuery(query);
        if (normalizedQuery.Length > 0)
        {
            query = query.Where(item => item.FirstNameSearch.Contains(normalizedQuery));
        }
        query = query.OrderBy(item => item.FirstName);

        return await query
            .Take(take)
            .Select(item => new BookingAccountLookupDto
            {
                Value = item.Id.ToString(),
                Label = item.FirstName,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BookingAccountSuggestionDto>> SuggestAsync(
        string field,
        SuggestBookingAccountRequest request,
        Func<IQueryable<BookingAccount>, IQueryable<BookingAccount>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var normalizedQuery = NormalizeSearchValue(request.Query);
        var take = Math.Clamp(request.Take, 1, MaxSuggestionCount);
        var query = _db.BookingAccounts.AsNoTracking();
        query = authorizeQuery(query);
        switch (NormalizeField(field))
        {
            case "firstname":
                return await query
                    .Where(item => item.FirstName != null)
                    .Where(item => normalizedQuery.Length == 0 || item.FirstNameSearch.Contains(normalizedQuery))
                    .Select(item => item.FirstName!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Take(take)
                    .Select(value => new BookingAccountSuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            case "lastname":
                return await query
                    .Where(item => item.LastName != null)
                    .Where(item => normalizedQuery.Length == 0 || item.LastNameSearch.Contains(normalizedQuery))
                    .Select(item => item.LastName!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Take(take)
                    .Select(value => new BookingAccountSuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            case "phone":
                return await query
                    .Where(item => item.Phone != null)
                    .Where(item => normalizedQuery.Length == 0 || item.PhoneSearch.Contains(normalizedQuery))
                    .Select(item => item.Phone!)
                    .Distinct()
                    .OrderBy(value => value)
                    .Take(take)
                    .Select(value => new BookingAccountSuggestionDto
                    {
                        Value = value,
                        Label = value,
                    })
                    .ToListAsync(cancellationToken);
            default:
                break;
        }

        return Array.Empty<BookingAccountSuggestionDto>();
    }

    public async Task<IReadOnlyList<BookingAccountOptionDto>> OptionsAsync(
        string field,
        Func<IQueryable<BookingAccount>, IQueryable<BookingAccount>> authorizeQuery,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentNullException.ThrowIfNull(authorizeQuery);
        var query = _db.BookingAccounts.AsNoTracking();
        query = authorizeQuery(query);
        switch (NormalizeField(field))
        {
            default:
                break;
        }

        return Array.Empty<BookingAccountOptionDto>();
    }

    public async Task<RestCrudValidationResult> ValidateCreateAsync(
        CreateBookingAccountRequest request,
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
        BookingAccount entity,
        UpdateBookingAccountRequest request,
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
        BookingAccount entity,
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

    public async Task<BookingAccount> CreateAsync(
        CreateBookingAccountRequest request,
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

    public async Task<BookingAccount> UpdateAsync(
        BookingAccount entity,
        UpdateBookingAccountRequest request,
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
        BookingAccount entity,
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
        BookingAccount entity,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return Array.Empty<string>();
    }

    public BookingAccountDto ToDto(BookingAccount entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return new BookingAccountDto
        {
            Id = entity.Id,
            FirstName = entity.FirstName,
            LastName = entity.LastName,
            Phone = entity.Phone,
        };
    }

    private static IQueryable<BookingAccount> ApplyFilters(
        IQueryable<BookingAccount> query,
        IReadOnlyList<ListBookingAccountFilter>? filters)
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
            case "firstname":
                if (normalizedFilterValue.Length == 0)
                {
                    break;
                }
                query = filterOperator switch
                {
                    "equals" => query.Where(item => item.FirstNameSearch == normalizedFilterValue),
                    "startsWith" => query.Where(item => item.FirstNameSearch.StartsWith(normalizedFilterValue)),
                    _ => query.Where(item => item.FirstNameSearch.Contains(normalizedFilterValue)),
                };
                break;
            case "lastname":
                if (normalizedFilterValue.Length == 0)
                {
                    break;
                }
                query = filterOperator switch
                {
                    "equals" => query.Where(item => item.LastNameSearch == normalizedFilterValue),
                    "startsWith" => query.Where(item => item.LastNameSearch.StartsWith(normalizedFilterValue)),
                    _ => query.Where(item => item.LastNameSearch.Contains(normalizedFilterValue)),
                };
                break;
            case "phone":
                if (normalizedFilterValue.Length == 0)
                {
                    break;
                }
                query = filterOperator switch
                {
                    "equals" => query.Where(item => item.PhoneSearch == normalizedFilterValue),
                    "startsWith" => query.Where(item => item.PhoneSearch.StartsWith(normalizedFilterValue)),
                    _ => query.Where(item => item.PhoneSearch.Contains(normalizedFilterValue)),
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

    private static IOrderedQueryable<BookingAccount> ApplySort(
        IQueryable<BookingAccount> query,
        IReadOnlyList<ListBookingAccountSort>? sortItems)
    {
        IOrderedQueryable<BookingAccount>? ordered = null;

        foreach (var sort in sortItems ?? Array.Empty<ListBookingAccountSort>())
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
            case "firstname":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.FirstName) : query.OrderBy(item => item.FirstName))
                    : (descending ? ordered.ThenByDescending(item => item.FirstName) : ordered.ThenBy(item => item.FirstName));
                break;
            case "lastname":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.LastName) : query.OrderBy(item => item.LastName))
                    : (descending ? ordered.ThenByDescending(item => item.LastName) : ordered.ThenBy(item => item.LastName));
                break;
            case "phone":
                ordered = ordered is null
                    ? (descending ? query.OrderByDescending(item => item.Phone) : query.OrderBy(item => item.Phone))
                    : (descending ? ordered.ThenByDescending(item => item.Phone) : ordered.ThenBy(item => item.Phone));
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

    private static bool HasMeaningfulFilter(ListBookingAccountFilter filter)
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
