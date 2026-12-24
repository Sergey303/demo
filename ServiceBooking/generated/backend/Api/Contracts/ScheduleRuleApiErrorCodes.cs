namespace Demo.ServiceBooking.Api.Contracts;

public static class ScheduleRuleApiErrorCodes
{
    public const string NotFound = "schedule.rule.not_found";
    public const string ValidationFailed = "schedule.rule.validation_failed";
    public const string IdempotencyConflict = "schedule.rule.idempotency_conflict";
    public const string IdempotencyKeyRequired = "schedule.rule.idempotency_key_required";
    public const string IdempotencyKeyInvalid = "schedule.rule.idempotency_key_invalid";
}
