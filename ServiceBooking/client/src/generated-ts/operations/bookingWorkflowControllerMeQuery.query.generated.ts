import { defineQueryBinding } from "../runtime/queryRuntime";
import { bookingWorkflowControllerMeTransportMetadata } from "./bookingWorkflowControllerMeTransport.transport.generated";
import type { AccountView } from "../booking-workflow/types/AccountView.generated";
export const bookingWorkflowControllerMeQuery = defineQueryBinding<void, AccountView>({
  endpointKey: "get:/api/me",
  transportMetadata: bookingWorkflowControllerMeTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": [], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
