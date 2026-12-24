import { defineQueryBinding } from "../runtime/queryRuntime";
import { bookingWorkflowControllerMyBookingsTransportMetadata } from "./bookingWorkflowControllerMyBookingsTransport.transport.generated";
import type { ClientBookingList } from "../booking-workflow/types/ClientBookingList.generated";
export const bookingWorkflowControllerMyBookingsQuery = defineQueryBinding<void, ClientBookingList>({
  endpointKey: "get:/api/me/bookings",
  transportMetadata: bookingWorkflowControllerMyBookingsTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": [], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
