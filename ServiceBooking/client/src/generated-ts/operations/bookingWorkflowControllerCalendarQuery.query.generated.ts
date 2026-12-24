import { defineQueryBinding } from "../runtime/queryRuntime";
import { bookingWorkflowControllerCalendarTransportMetadata } from "./bookingWorkflowControllerCalendarTransport.transport.generated";
import type { CalendarView } from "../booking-workflow/types/CalendarView.generated";
export const bookingWorkflowControllerCalendarQuery = defineQueryBinding<{ slug: string; }, CalendarView>({
  endpointKey: "get:/api/calendar/{slug}",
  transportMetadata: bookingWorkflowControllerCalendarTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": [], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
