namespace Demo.ServiceBooking.Api.Contracts;

public static class BookingApiErrorCodes
{
    public const string NotFound = "booking.not_found";
    public const string ValidationFailed = "booking.validation_failed";
    public const string IdempotencyConflict = "booking.idempotency_conflict";
    public const string IdempotencyKeyRequired = "booking.idempotency_key_required";
    public const string IdempotencyKeyInvalid = "booking.idempotency_key_invalid";
}
