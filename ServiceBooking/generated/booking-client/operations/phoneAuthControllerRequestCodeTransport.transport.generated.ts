import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/phoneAuthControllerRequestCodeTransport.metadata.generated.json";
import type { PhoneCodeRequest } from "../auth/types/PhoneCodeRequest.generated";import type { PhoneCodeResponse } from "../auth/types/PhoneCodeResponse.generated";
export const phoneAuthControllerRequestCodeTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const phoneAuthControllerRequestCodeTransport = defineEndpointTransport<PhoneCodeRequest, PhoneCodeResponse>(phoneAuthControllerRequestCodeTransportMetadata);
