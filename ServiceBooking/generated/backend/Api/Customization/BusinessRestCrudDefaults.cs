#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Persistence;

namespace Demo.ServiceBooking.Api.Customization;

public sealed class BusinessStandardCreateValidator
    : IRestCreateValidator<Business, CreateBusinessRequest>
{
    public ValueTask<RestCrudValidationResult> ValidateAsync(
        CreateBusinessRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        if (request.OwnerAccountId == Guid.Empty)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "OwnerAccountId"));
        }
        if (request.Name is not null && request.Name.Length > 140)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "Name"));
        }
        if (string.IsNullOrWhiteSpace(request.Slug))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "Slug"));
        }
        if (request.Slug.Length > 80)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "Slug"));
        }
        if (string.IsNullOrWhiteSpace(request.TimeZoneId))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "TimeZoneId"));
        }
        if (request.TimeZoneId.Length > 80)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "TimeZoneId"));
        }
        return ValueTask.FromResult(RestCrudValidationResult.Valid);
    }
}

public sealed class BusinessStandardUpdateValidator
    : IRestUpdateValidator<Business, UpdateBusinessRequest>
{
    public ValueTask<RestCrudValidationResult> ValidateAsync(
        Business entity,
        UpdateBusinessRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        if (request.OwnerAccountId == Guid.Empty)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "OwnerAccountId"));
        }
        if (request.Name is not null && request.Name.Length > 140)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "Name"));
        }
        if (string.IsNullOrWhiteSpace(request.Slug))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "Slug"));
        }
        if (request.Slug.Length > 80)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "Slug"));
        }
        if (string.IsNullOrWhiteSpace(request.TimeZoneId))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "TimeZoneId"));
        }
        if (request.TimeZoneId.Length > 80)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "TimeZoneId"));
        }
        return ValueTask.FromResult(RestCrudValidationResult.Valid);
    }
}

public sealed class BusinessDefaultCreateMutator
    : IRestCreateMutator<Business, CreateBusinessRequest>
{
    private readonly ServiceBookingDbContext _db;

    public BusinessDefaultCreateMutator(ServiceBookingDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public Task<Business> MutateAsync(
        CreateBusinessRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        var entity = new Business
        {
            Id = Guid.NewGuid(),
            OwnerAccountId = request.OwnerAccountId,
            Name = request.Name,
            Slug = request.Slug,
            TimeZoneId = request.TimeZoneId,
            CreationTime = DateTime.UtcNow,
            CreatorId = context.CurrentUserId,
            CreatorPositionId = context.CurrentAuditPositionId,
            IsDeleted = false,
            NameSearch = NormalizeSearchValue(request.Name),
            SlugSearch = NormalizeSearchValue(request.Slug),
            TimeZoneIdSearch = NormalizeSearchValue(request.TimeZoneId),
        };
        _db.Businesses.Add(entity);
        return Task.FromResult(entity);
    }

    private static string NormalizeSearchValue(string? value)
    {
        return value?.Trim().ToUpperInvariant() ?? string.Empty;
    }
}

public sealed class BusinessDefaultUpdateMutator
    : IRestUpdateMutator<Business, UpdateBusinessRequest>
{
    public BusinessDefaultUpdateMutator(ServiceBookingDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
    }

    public Task<Business> MutateAsync(
        Business entity,
        UpdateBusinessRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        entity.OwnerAccountId = request.OwnerAccountId;
        entity.Name = request.Name;
        entity.Slug = request.Slug;
        entity.TimeZoneId = request.TimeZoneId;
        entity.NameSearch = NormalizeSearchValue(request.Name);
        entity.SlugSearch = NormalizeSearchValue(request.Slug);
        entity.TimeZoneIdSearch = NormalizeSearchValue(request.TimeZoneId);
        entity.LastModificationTime = DateTime.UtcNow;
        entity.LastModifierId = context.CurrentUserId;
        entity.LastModifierPositionId = context.CurrentAuditPositionId;
        return Task.FromResult(entity);
    }

    private static string NormalizeSearchValue(string? value)
    {
        return value?.Trim().ToUpperInvariant() ?? string.Empty;
    }
}

public sealed class BusinessDefaultDeleteMutator
    : IRestDeleteMutator<Business>
{
    private readonly ServiceBookingDbContext _db;

    public BusinessDefaultDeleteMutator(ServiceBookingDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public Task MutateAsync(
        Business entity,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        entity.IsDeleted = true;
        entity.DeletionTime = DateTime.UtcNow;
        entity.DeleterId = context.CurrentUserId;
        entity.DeleterPositionId = context.CurrentAuditPositionId;
        return Task.CompletedTask;
    }
}
