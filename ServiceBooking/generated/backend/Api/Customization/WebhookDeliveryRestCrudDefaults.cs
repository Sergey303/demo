#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Persistence;

namespace Demo.ServiceBooking.Api.Customization;

public sealed class WebhookDeliveryStandardCreateValidator
    : IRestCreateValidator<WebhookDelivery, CreateWebhookDeliveryRequest>
{
    public ValueTask<RestCrudValidationResult> ValidateAsync(
        CreateWebhookDeliveryRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        if (request.BookingId == Guid.Empty)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "BookingId"));
        }
        if (string.IsNullOrWhiteSpace(request.EventType))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "EventType"));
        }
        if (request.EventType.Length > 50)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "EventType"));
        }
        if (string.IsNullOrWhiteSpace(request.Status))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "Status"));
        }
        if (request.Status.Length > 20)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "Status"));
        }
        if (string.IsNullOrWhiteSpace(request.PayloadJson))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "PayloadJson"));
        }
        if (request.PayloadJson.Length > 4000)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "PayloadJson"));
        }
        return ValueTask.FromResult(RestCrudValidationResult.Valid);
    }
}

public sealed class WebhookDeliveryStandardUpdateValidator
    : IRestUpdateValidator<WebhookDelivery, UpdateWebhookDeliveryRequest>
{
    public ValueTask<RestCrudValidationResult> ValidateAsync(
        WebhookDelivery entity,
        UpdateWebhookDeliveryRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        if (request.BookingId == Guid.Empty)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "BookingId"));
        }
        if (string.IsNullOrWhiteSpace(request.EventType))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "EventType"));
        }
        if (request.EventType.Length > 50)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "EventType"));
        }
        if (string.IsNullOrWhiteSpace(request.Status))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "Status"));
        }
        if (request.Status.Length > 20)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "Status"));
        }
        if (string.IsNullOrWhiteSpace(request.PayloadJson))
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.required", "PayloadJson"));
        }
        if (request.PayloadJson.Length > 4000)
        {
            return ValueTask.FromResult(RestCrudValidationResult.Failure(RestCrudValidationFailureKind.Validation, "validation.max_length", "PayloadJson"));
        }
        return ValueTask.FromResult(RestCrudValidationResult.Valid);
    }
}

public sealed class WebhookDeliveryDefaultCreateMutator
    : IRestCreateMutator<WebhookDelivery, CreateWebhookDeliveryRequest>
{
    private readonly ServiceBookingDbContext _db;

    public WebhookDeliveryDefaultCreateMutator(ServiceBookingDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public Task<WebhookDelivery> MutateAsync(
        CreateWebhookDeliveryRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        var entity = new WebhookDelivery
        {
            Id = Guid.NewGuid(),
            BookingId = request.BookingId,
            EventType = request.EventType,
            Status = request.Status,
            PayloadJson = request.PayloadJson,
            Attempts = request.Attempts,
            NextAttemptAtUtc = request.NextAttemptAtUtc,
            CreatedAtUtc = request.CreatedAtUtc,
            CreationTime = DateTime.UtcNow,
            CreatorId = context.CurrentUserId,
            CreatorPositionId = context.CurrentAuditPositionId,
            IsDeleted = false,
            EventTypeSearch = NormalizeSearchValue(request.EventType),
            StatusSearch = NormalizeSearchValue(request.Status),
            PayloadJsonSearch = NormalizeSearchValue(request.PayloadJson),
        };
        _db.WebhookDeliveries.Add(entity);
        return Task.FromResult(entity);
    }

    private static string NormalizeSearchValue(string? value)
    {
        return value?.Trim().ToUpperInvariant() ?? string.Empty;
    }
}

public sealed class WebhookDeliveryDefaultUpdateMutator
    : IRestUpdateMutator<WebhookDelivery, UpdateWebhookDeliveryRequest>
{
    public WebhookDeliveryDefaultUpdateMutator(ServiceBookingDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
    }

    public Task<WebhookDelivery> MutateAsync(
        WebhookDelivery entity,
        UpdateWebhookDeliveryRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        entity.BookingId = request.BookingId;
        entity.EventType = request.EventType;
        entity.Status = request.Status;
        entity.PayloadJson = request.PayloadJson;
        entity.Attempts = request.Attempts;
        entity.NextAttemptAtUtc = request.NextAttemptAtUtc;
        entity.CreatedAtUtc = request.CreatedAtUtc;
        entity.EventTypeSearch = NormalizeSearchValue(request.EventType);
        entity.StatusSearch = NormalizeSearchValue(request.Status);
        entity.PayloadJsonSearch = NormalizeSearchValue(request.PayloadJson);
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

public sealed class WebhookDeliveryDefaultDeleteMutator
    : IRestDeleteMutator<WebhookDelivery>
{
    private readonly ServiceBookingDbContext _db;

    public WebhookDeliveryDefaultDeleteMutator(ServiceBookingDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public Task MutateAsync(
        WebhookDelivery entity,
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
