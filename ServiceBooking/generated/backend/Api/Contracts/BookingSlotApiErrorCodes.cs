namespace Demo.ServiceBooking.Api.Contracts;

public static class BookingSlotApiErrorCodes
{
    public const string NotFound = "booking.slot.not_found";
    public const string ValidationFailed = "booking.slot.validation_failed";
    public const string IdempotencyConflict = "booking.slot.idempotency_conflict";
    public const string IdempotencyKeyRequired = "booking.slot.idempotency_key_required";
    public const string IdempotencyKeyInvalid = "booking.slot.idempotency_key_invalid";
}
