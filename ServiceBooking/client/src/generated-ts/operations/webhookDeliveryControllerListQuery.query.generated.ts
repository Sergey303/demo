import { defineQueryBinding } from "../runtime/queryRuntime";
import { webhookDeliveryControllerListTransportMetadata } from "./webhookDeliveryControllerListTransport.transport.generated";
import type { ListWebhookDeliveryRequest } from "../webhookdeliveries/types/ListWebhookDeliveryRequest.generated";import type { ListWebhookDeliveryResult } from "../webhookdeliveries/types/ListWebhookDeliveryResult.generated";
export const webhookDeliveryControllerListQuery = defineQueryBinding<{ request: ListWebhookDeliveryRequest; }, ListWebhookDeliveryResult>({
  endpointKey: "get:/api/webhookdeliveries",
  transportMetadata: webhookDeliveryControllerListTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["WebhookDelivery.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
