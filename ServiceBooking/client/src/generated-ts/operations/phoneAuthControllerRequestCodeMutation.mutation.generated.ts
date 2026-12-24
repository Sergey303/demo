import { defineMutationBinding } from "../runtime/mutationRuntime";
import { phoneAuthControllerRequestCodeTransportMetadata } from "./phoneAuthControllerRequestCodeTransport.transport.generated";
import type { PhoneCodeRequest } from "../auth/types/PhoneCodeRequest.generated";import type { PhoneCodeResponse } from "../auth/types/PhoneCodeResponse.generated";
export const phoneAuthControllerRequestCodeMutation = defineMutationBinding<PhoneCodeRequest, PhoneCodeResponse>({
  endpointKey: "post:/api/auth/request-code",
  transportMetadata: phoneAuthControllerRequestCodeTransportMetadata,
  invalidatesEndpointKeys: [],
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": [], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
