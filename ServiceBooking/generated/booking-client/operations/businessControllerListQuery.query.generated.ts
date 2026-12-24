import { defineQueryBinding } from "../runtime/queryRuntime";
import { businessControllerListTransportMetadata } from "./businessControllerListTransport.transport.generated";
import type { ListBusinessRequest } from "../businesses/types/ListBusinessRequest.generated";import type { ListBusinessResult } from "../businesses/types/ListBusinessResult.generated";
export const businessControllerListQuery = defineQueryBinding<{ request: ListBusinessRequest; }, ListBusinessResult>({
  endpointKey: "get:/api/businesses",
  transportMetadata: businessControllerListTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["Business.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
