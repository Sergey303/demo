import { defineQueryBinding } from "../runtime/queryRuntime";
import { webhookDeliveryControllerGetTransportMetadata } from "./webhookDeliveryControllerGetTransport.transport.generated";
import type { WebhookDeliveryDto } from "../webhookdeliveries/types/WebhookDeliveryDto.generated";
export const webhookDeliveryControllerGetQuery = defineQueryBinding<{ id: string; }, WebhookDeliveryDto>({
  endpointKey: "get:/api/webhookdeliveries/{id}",
  transportMetadata: webhookDeliveryControllerGetTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["WebhookDelivery.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: ["webhook.delivery.not_found"],
});
