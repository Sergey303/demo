#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Persistence;

namespace Demo.ServiceBooking.Api.Customization;

public sealed class BookingStandardCreateValidator
    : IRestCreateValidator<Booking, CreateBookingRequest>
{
    public ValueTask<RestCrudValidationResult> ValidateAsync(
        CreateBookingRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        if (request.SlotId == Guid.Empty)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "SlotId"));
        }
        if (request.ClientAccountId == Guid.Empty)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "ClientAccountId"));
        }
        if (string.IsNullOrWhiteSpace(request.Status))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "Status"));
        }
        if (request.Status.Length > 20)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "Status"));
        }
        return ValueTask.FromResult(RestCrudValidationResult.Valid);
    }
}

public sealed class BookingStandardUpdateValidator
    : IRestUpdateValidator<Booking, UpdateBookingRequest>
{
    public ValueTask<RestCrudValidationResult> ValidateAsync(
        Booking entity,
        UpdateBookingRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        if (request.SlotId == Guid.Empty)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "SlotId"));
        }
        if (request.ClientAccountId == Guid.Empty)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "ClientAccountId"));
        }
        if (string.IsNullOrWhiteSpace(request.Status))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "Status"));
        }
        if (request.Status.Length > 20)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "Status"));
        }
        return ValueTask.FromResult(RestCrudValidationResult.Valid);
    }
}

public sealed class BookingDefaultCreateMutator
    : IRestCreateMutator<Booking, CreateBookingRequest>
{
    private readonly ServiceBookingDbContext _db;

    public BookingDefaultCreateMutator(ServiceBookingDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public Task<Booking> MutateAsync(
        CreateBookingRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        var entity = new Booking
        {
            Id = Guid.NewGuid(),
            SlotId = request.SlotId,
            ClientAccountId = request.ClientAccountId,
            Status = request.Status,
            CreatedAtUtc = request.CreatedAtUtc,
            CancelledAtUtc = request.CancelledAtUtc,
            CreationTime = DateTime.UtcNow,
            CreatorId = context.CurrentUserId,
            CreatorPositionId = context.CurrentAuditPositionId,
            IsDeleted = false,
            StatusSearch = NormalizeSearchValue(request.Status),
        };
        _db.Bookings.Add(entity);
        return Task.FromResult(entity);
    }

    private static string NormalizeSearchValue(string? value)
    {
        return value?.Trim().ToUpperInvariant() ?? string.Empty;
    }
}

public sealed class BookingDefaultUpdateMutator
    : IRestUpdateMutator<Booking, UpdateBookingRequest>
{
    public BookingDefaultUpdateMutator(ServiceBookingDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
    }

    public Task<Booking> MutateAsync(
        Booking entity,
        UpdateBookingRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        entity.SlotId = request.SlotId;
        entity.ClientAccountId = request.ClientAccountId;
        entity.Status = request.Status;
        entity.CreatedAtUtc = request.CreatedAtUtc;
        entity.CancelledAtUtc = request.CancelledAtUtc;
        entity.StatusSearch = NormalizeSearchValue(request.Status);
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

public sealed class BookingDefaultDeleteMutator
    : IRestDeleteMutator<Booking>
{
    private readonly ServiceBookingDbContext _db;

    public BookingDefaultDeleteMutator(ServiceBookingDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public Task MutateAsync(
        Booking entity,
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
