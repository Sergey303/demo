import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/webhookDeliveryControllerListTransport.metadata.generated.json";
import type { ListWebhookDeliveryRequest } from "../webhookdeliveries/types/ListWebhookDeliveryRequest.generated";import type { ListWebhookDeliveryResult } from "../webhookdeliveries/types/ListWebhookDeliveryResult.generated";
export const webhookDeliveryControllerListTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const webhookDeliveryControllerListTransport = defineEndpointTransport<{ request: ListWebhookDeliveryRequest; }, ListWebhookDeliveryResult>(webhookDeliveryControllerListTransportMetadata);
