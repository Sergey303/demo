// ------------------------------------------------------------------------------
// GENERATED FILE - source: webhookdeliveries/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { webhookDeliveryControllerListQuery } from "./webhookDeliveryControllerListQuery.query.generated";
import type { ListWebhookDeliveryRequest } from "../webhookdeliveries/types/ListWebhookDeliveryRequest.generated";
import type { ListWebhookDeliveryResult } from "../webhookdeliveries/types/ListWebhookDeliveryResult.generated";

export function useWebhookDeliveryControllerListQuery(
  input: GeneratedEndpointInput<{ request: ListWebhookDeliveryRequest; }>,
  options?: GeneratedQueryOptions<ListWebhookDeliveryResult>,
  _config?: unknown,
) {
  return useGeneratedQuery(webhookDeliveryControllerListQuery, input, options);
}
