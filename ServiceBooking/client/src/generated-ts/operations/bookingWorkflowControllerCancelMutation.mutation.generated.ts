import { defineMutationBinding } from "../runtime/mutationRuntime";
import { bookingWorkflowControllerCancelTransportMetadata } from "./bookingWorkflowControllerCancelTransport.transport.generated";
import type { BookingView } from "../booking-workflow/types/BookingView.generated";
export const bookingWorkflowControllerCancelMutation = defineMutationBinding<{ id: string; }, BookingView>({
  endpointKey: "post:/api/me/bookings/{id}/cancel",
  transportMetadata: bookingWorkflowControllerCancelTransportMetadata,
  invalidatesEndpointKeys: ["get:/api/business/bookings", "get:/api/calendar/{slug}", "get:/api/me/bookings"],
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": [], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
