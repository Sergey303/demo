// ------------------------------------------------------------------------------
// GENERATED FILE - source: webhookdeliveries/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { webhookDeliveryControllerGetQuery } from "./webhookDeliveryControllerGetQuery.query.generated";
import type { WebhookDeliveryDto } from "../webhookdeliveries/types/WebhookDeliveryDto.generated";

export function useWebhookDeliveryControllerGetQuery(
  input: GeneratedEndpointInput<{ id: string; }>,
  options?: GeneratedQueryOptions<WebhookDeliveryDto>,
  _config?: unknown,
) {
  return useGeneratedQuery(webhookDeliveryControllerGetQuery, input, options);
}
