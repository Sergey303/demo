import { defineMutationBinding } from "../runtime/mutationRuntime";
import { phoneAuthControllerVerifyCodeTransportMetadata } from "./phoneAuthControllerVerifyCodeTransport.transport.generated";
import type { AuthResponse } from "../auth/types/AuthResponse.generated";import type { PhoneVerifyRequest } from "../auth/types/PhoneVerifyRequest.generated";
export const phoneAuthControllerVerifyCodeMutation = defineMutationBinding<PhoneVerifyRequest, AuthResponse>({
  endpointKey: "post:/api/auth/verify-code",
  transportMetadata: phoneAuthControllerVerifyCodeTransportMetadata,
  invalidatesEndpointKeys: [],
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": [], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
