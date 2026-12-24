import { defineMutationBinding } from "../runtime/mutationRuntime";
import { bookingWorkflowControllerBookTransportMetadata } from "./bookingWorkflowControllerBookTransport.transport.generated";
import type { BookingView } from "../booking-workflow/types/BookingView.generated";import type { CreateBookingInput } from "../booking-workflow/types/CreateBookingInput.generated";
export const bookingWorkflowControllerBookMutation = defineMutationBinding<{ slug: string; body: CreateBookingInput; }, BookingView>({
  endpointKey: "post:/api/calendar/{slug}/bookings",
  transportMetadata: bookingWorkflowControllerBookTransportMetadata,
  invalidatesEndpointKeys: ["get:/api/business/bookings", "get:/api/calendar/{slug}", "get:/api/me/bookings"],
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": [], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
