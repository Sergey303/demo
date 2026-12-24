// ------------------------------------------------------------------------------
// GENERATED FILE - source: webhookdeliveries/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { ListWebhookDeliveryFilter } from "./ListWebhookDeliveryFilter.generated";
import type { ListWebhookDeliverySort } from "./ListWebhookDeliverySort.generated";

export interface ListWebhookDeliveryRequest {
  "filters": ListWebhookDeliveryFilter[];
  "page": number;
  "pageSize": number;
  "sort": ListWebhookDeliverySort[];
}
export const ListWebhookDeliveryRequestTypeKey = "Demo.ServiceBooking.Api.Contracts.ListWebhookDeliveryRequest" as const;
