// ------------------------------------------------------------------------------
// GENERATED FILE - source: webhookdeliveries/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

export interface WebhookDeliveryDto {
  "attempts": number;
  "bookingId": string;
  "createdAtUtc": string;
  "eventType": string;
  "id": string;
  "nextAttemptAtUtc": string;
  "payloadJson": string;
  "status": string;
}
export const WebhookDeliveryDtoTypeKey = "Demo.ServiceBooking.Api.Contracts.WebhookDeliveryDto" as const;
