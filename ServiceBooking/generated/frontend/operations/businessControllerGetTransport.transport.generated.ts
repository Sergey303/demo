import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/businessControllerGetTransport.metadata.generated.json";
import type { BusinessDto } from "../businesses/types/BusinessDto.generated";
export const businessControllerGetTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const businessControllerGetTransport = defineEndpointTransport<{ id: string; }, BusinessDto>(businessControllerGetTransportMetadata);
