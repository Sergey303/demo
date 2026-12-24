import { defineQueryBinding } from "../runtime/queryRuntime";
import { bookingControllerListTransportMetadata } from "./bookingControllerListTransport.transport.generated";
import type { ListBookingRequest } from "../bookings/types/ListBookingRequest.generated";import type { ListBookingResult } from "../bookings/types/ListBookingResult.generated";
export const bookingControllerListQuery = defineQueryBinding<{ request: ListBookingRequest; }, ListBookingResult>({
  endpointKey: "get:/api/bookings",
  transportMetadata: bookingControllerListTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["Booking.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
