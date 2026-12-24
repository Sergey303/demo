import { defineMutationBinding } from "../runtime/mutationRuntime";
import { bookingWorkflowControllerPutScheduleTransportMetadata } from "./bookingWorkflowControllerPutScheduleTransport.transport.generated";
import type { ScheduleInput } from "../booking-workflow/types/ScheduleInput.generated";import type { ScheduleView } from "../booking-workflow/types/ScheduleView.generated";
export const bookingWorkflowControllerPutScheduleMutation = defineMutationBinding<ScheduleInput, ScheduleView>({
  endpointKey: "put:/api/business/schedule",
  transportMetadata: bookingWorkflowControllerPutScheduleTransportMetadata,
  invalidatesEndpointKeys: ["get:/api/business/schedule", "get:/api/calendar/{slug}"],
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": [], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
