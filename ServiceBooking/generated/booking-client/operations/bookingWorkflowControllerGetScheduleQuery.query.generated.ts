import { defineQueryBinding } from "../runtime/queryRuntime";
import { bookingWorkflowControllerGetScheduleTransportMetadata } from "./bookingWorkflowControllerGetScheduleTransport.transport.generated";
import type { ScheduleView } from "../booking-workflow/types/ScheduleView.generated";
export const bookingWorkflowControllerGetScheduleQuery = defineQueryBinding<void, ScheduleView>({
  endpointKey: "get:/api/business/schedule",
  transportMetadata: bookingWorkflowControllerGetScheduleTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": [], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
