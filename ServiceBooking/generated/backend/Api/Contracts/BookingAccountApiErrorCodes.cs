namespace Demo.ServiceBooking.Api.Contracts;

public static class BookingAccountApiErrorCodes
{
    public const string NotFound = "booking.account.not_found";
    public const string ValidationFailed = "booking.account.validation_failed";
    public const string IdempotencyConflict = "booking.account.idempotency_conflict";
    public const string IdempotencyKeyRequired = "booking.account.idempotency_key_required";
    public const string IdempotencyKeyInvalid = "booking.account.idempotency_key_invalid";
}
