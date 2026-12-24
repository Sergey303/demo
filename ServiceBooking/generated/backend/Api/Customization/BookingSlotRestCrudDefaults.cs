#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Persistence;

namespace Demo.ServiceBooking.Api.Customization;

public sealed class BookingSlotStandardCreateValidator
    : IRestCreateValidator<BookingSlot, CreateBookingSlotRequest>
{
    public ValueTask<RestCrudValidationResult> ValidateAsync(
        CreateBookingSlotRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        if (request.BusinessId == Guid.Empty)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "BusinessId"));
        }
        if (string.IsNullOrWhiteSpace(request.Mode))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "Mode"));
        }
        if (request.Mode.Length > 16)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "Mode"));
        }
        return ValueTask.FromResult(RestCrudValidationResult.Valid);
    }
}

public sealed class BookingSlotStandardUpdateValidator
    : IRestUpdateValidator<BookingSlot, UpdateBookingSlotRequest>
{
    public ValueTask<RestCrudValidationResult> ValidateAsync(
        BookingSlot entity,
        UpdateBookingSlotRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        if (request.BusinessId == Guid.Empty)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "BusinessId"));
        }
        if (string.IsNullOrWhiteSpace(request.Mode))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "Mode"));
        }
        if (request.Mode.Length > 16)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "Mode"));
        }
        return ValueTask.FromResult(RestCrudValidationResult.Valid);
    }
}

public sealed class BookingSlotDefaultCreateMutator
    : IRestCreateMutator<BookingSlot, CreateBookingSlotRequest>
{
    private readonly ServiceBookingDbContext _db;

    public BookingSlotDefaultCreateMutator(ServiceBookingDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public Task<BookingSlot> MutateAsync(
        CreateBookingSlotRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        var entity = new BookingSlot
        {
            Id = Guid.NewGuid(),
            BusinessId = request.BusinessId,
            StartsAtUtc = request.StartsAtUtc,
            Capacity = request.Capacity,
            Mode = request.Mode,
            IsOpen = request.IsOpen,
            CreationTime = DateTime.UtcNow,
            CreatorId = context.CurrentUserId,
            CreatorPositionId = context.CurrentAuditPositionId,
            IsDeleted = false,
            ModeSearch = NormalizeSearchValue(request.Mode),
        };
        _db.BookingSlots.Add(entity);
        return Task.FromResult(entity);
    }

    private static string NormalizeSearchValue(string? value)
    {
        return value?.Trim().ToUpperInvariant() ?? string.Empty;
    }
}

public sealed class BookingSlotDefaultUpdateMutator
    : IRestUpdateMutator<BookingSlot, UpdateBookingSlotRequest>
{
    public BookingSlotDefaultUpdateMutator(ServiceBookingDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
    }

    public Task<BookingSlot> MutateAsync(
        BookingSlot entity,
        UpdateBookingSlotRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        entity.BusinessId = request.BusinessId;
        entity.StartsAtUtc = request.StartsAtUtc;
        entity.Capacity = request.Capacity;
        entity.Mode = request.Mode;
        entity.IsOpen = request.IsOpen;
        entity.ModeSearch = NormalizeSearchValue(request.Mode);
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

public sealed class BookingSlotDefaultDeleteMutator
    : IRestDeleteMutator<BookingSlot>
{
    private readonly ServiceBookingDbContext _db;

    public BookingSlotDefaultDeleteMutator(ServiceBookingDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public Task MutateAsync(
        BookingSlot entity,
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
