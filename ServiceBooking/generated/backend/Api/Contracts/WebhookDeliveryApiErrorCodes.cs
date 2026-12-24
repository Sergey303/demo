namespace Demo.ServiceBooking.Api.Contracts;

public static class WebhookDeliveryApiErrorCodes
{
    public const string NotFound = "webhook.delivery.not_found";
    public const string ValidationFailed = "webhook.delivery.validation_failed";
    public const string IdempotencyConflict = "webhook.delivery.idempotency_conflict";
    public const string IdempotencyKeyRequired = "webhook.delivery.idempotency_key_required";
    public const string IdempotencyKeyInvalid = "webhook.delivery.idempotency_key_invalid";
}
