#nullable enable

using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Persistence;

namespace Demo.ServiceBooking.Api.Customization;

public sealed class ScheduleRuleStandardCreateValidator
    : IRestCreateValidator<ScheduleRule, CreateScheduleRuleRequest>
{
    public ValueTask<RestCrudValidationResult> ValidateAsync(
        CreateScheduleRuleRequest request,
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

public sealed class ScheduleRuleStandardUpdateValidator
    : IRestUpdateValidator<ScheduleRule, UpdateScheduleRuleRequest>
{
    public ValueTask<RestCrudValidationResult> ValidateAsync(
        ScheduleRule entity,
        UpdateScheduleRuleRequest request,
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

public sealed class ScheduleRuleDefaultCreateMutator
    : IRestCreateMutator<ScheduleRule, CreateScheduleRuleRequest>
{
    private readonly ServiceBookingDbContext _db;

    public ScheduleRuleDefaultCreateMutator(ServiceBookingDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public Task<ScheduleRule> MutateAsync(
        CreateScheduleRuleRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        var entity = new ScheduleRule
        {
            Id = Guid.NewGuid(),
            BusinessId = request.BusinessId,
            Weekday = request.Weekday,
            StartMinute = request.StartMinute,
            EndMinute = request.EndMinute,
            Capacity = request.Capacity,
            Mode = request.Mode,
            CreationTime = DateTime.UtcNow,
            CreatorId = context.CurrentUserId,
            CreatorPositionId = context.CurrentAuditPositionId,
            IsDeleted = false,
            ModeSearch = NormalizeSearchValue(request.Mode),
        };
        _db.ScheduleRules.Add(entity);
        return Task.FromResult(entity);
    }

    private static string NormalizeSearchValue(string? value)
    {
        return value?.Trim().ToUpperInvariant() ?? string.Empty;
    }
}

public sealed class ScheduleRuleDefaultUpdateMutator
    : IRestUpdateMutator<ScheduleRule, UpdateScheduleRuleRequest>
{
    public ScheduleRuleDefaultUpdateMutator(ServiceBookingDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
    }

    public Task<ScheduleRule> MutateAsync(
        ScheduleRule entity,
        UpdateScheduleRuleRequest request,
        RestCrudMutationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        entity.BusinessId = request.BusinessId;
        entity.Weekday = request.Weekday;
        entity.StartMinute = request.StartMinute;
        entity.EndMinute = request.EndMinute;
        entity.Capacity = request.Capacity;
        entity.Mode = request.Mode;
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

public sealed class ScheduleRuleDefaultDeleteMutator
    : IRestDeleteMutator<ScheduleRule>
{
    private readonly ServiceBookingDbContext _db;

    public ScheduleRuleDefaultDeleteMutator(ServiceBookingDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public Task MutateAsync(
        ScheduleRule entity,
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
