import { defineMutationBinding } from "../runtime/mutationRuntime";
import { bookingWorkflowControllerCreateBusinessTransportMetadata } from "./bookingWorkflowControllerCreateBusinessTransport.transport.generated";
import type { BusinessView } from "../booking-workflow/types/BusinessView.generated";import type { CreateBusinessInput } from "../booking-workflow/types/CreateBusinessInput.generated";
export const bookingWorkflowControllerCreateBusinessMutation = defineMutationBinding<CreateBusinessInput, BusinessView>({
  endpointKey: "post:/api/business",
  transportMetadata: bookingWorkflowControllerCreateBusinessTransportMetadata,
  invalidatesEndpointKeys: ["get:/api/business/bookings", "get:/api/business/schedule", "get:/api/me"],
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": [], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
