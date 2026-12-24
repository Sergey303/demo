import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/webhookDeliveryControllerGetTransport.metadata.generated.json";
import type { WebhookDeliveryDto } from "../webhookdeliveries/types/WebhookDeliveryDto.generated";
export const webhookDeliveryControllerGetTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const webhookDeliveryControllerGetTransport = defineEndpointTransport<{ id: string; }, WebhookDeliveryDto>(webhookDeliveryControllerGetTransportMetadata);
