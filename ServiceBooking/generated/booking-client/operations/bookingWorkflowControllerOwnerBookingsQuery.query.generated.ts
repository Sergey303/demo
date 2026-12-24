import { defineQueryBinding } from "../runtime/queryRuntime";
import { bookingWorkflowControllerOwnerBookingsTransportMetadata } from "./bookingWorkflowControllerOwnerBookingsTransport.transport.generated";
import type { OwnerBookingList } from "../booking-workflow/types/OwnerBookingList.generated";
export const bookingWorkflowControllerOwnerBookingsQuery = defineQueryBinding<void, OwnerBookingList>({
  endpointKey: "get:/api/business/bookings",
  transportMetadata: bookingWorkflowControllerOwnerBookingsTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": [], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
