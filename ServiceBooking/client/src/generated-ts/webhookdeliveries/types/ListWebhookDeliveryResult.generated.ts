// ------------------------------------------------------------------------------
// GENERATED FILE - source: webhookdeliveries/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { WebhookDeliveryDto } from "./WebhookDeliveryDto.generated";

export interface ListWebhookDeliveryResult {
  "items": WebhookDeliveryDto[];
  "page": number;
  "pageSize": number;
  "totalCount": number;
}
export const ListWebhookDeliveryResultTypeKey = "Demo.ServiceBooking.Api.Contracts.ListWebhookDeliveryResult" as const;
