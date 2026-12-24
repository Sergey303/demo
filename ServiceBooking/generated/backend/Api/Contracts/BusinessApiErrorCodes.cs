namespace Demo.ServiceBooking.Api.Contracts;

public static class BusinessApiErrorCodes
{
    public const string NotFound = "business.not_found";
    public const string ValidationFailed = "business.validation_failed";
    public const string IdempotencyConflict = "business.idempotency_conflict";
    public const string IdempotencyKeyRequired = "business.idempotency_key_required";
    public const string IdempotencyKeyInvalid = "business.idempotency_key_invalid";
}
