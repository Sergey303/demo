import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/businessControllerListTransport.metadata.generated.json";
import type { ListBusinessRequest } from "../businesses/types/ListBusinessRequest.generated";import type { ListBusinessResult } from "../businesses/types/ListBusinessResult.generated";
export const businessControllerListTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const businessControllerListTransport = defineEndpointTransport<{ request: ListBusinessRequest; }, ListBusinessResult>(businessControllerListTransportMetadata);
