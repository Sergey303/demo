import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/phoneAuthControllerVerifyCodeTransport.metadata.generated.json";
import type { AuthResponse } from "../auth/types/AuthResponse.generated";import type { PhoneVerifyRequest } from "../auth/types/PhoneVerifyRequest.generated";
export const phoneAuthControllerVerifyCodeTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const phoneAuthControllerVerifyCodeTransport = defineEndpointTransport<PhoneVerifyRequest, AuthResponse>(phoneAuthControllerVerifyCodeTransportMetadata);
