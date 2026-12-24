import { defineQueryBinding } from "../runtime/queryRuntime";
import { businessControllerGetTransportMetadata } from "./businessControllerGetTransport.transport.generated";
import type { BusinessDto } from "../businesses/types/BusinessDto.generated";
export const businessControllerGetQuery = defineQueryBinding<{ id: string; }, BusinessDto>({
  endpointKey: "get:/api/businesses/{id}",
  transportMetadata: businessControllerGetTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["Business.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: ["business.not_found"],
});
