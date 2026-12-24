import { defineQueryBinding } from "../runtime/queryRuntime";
import { bookingControllerGetTransportMetadata } from "./bookingControllerGetTransport.transport.generated";
import type { BookingDto } from "../bookings/types/BookingDto.generated";
export const bookingControllerGetQuery = defineQueryBinding<{ id: string; }, BookingDto>({
  endpointKey: "get:/api/bookings/{id}",
  transportMetadata: bookingControllerGetTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["Booking.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: ["booking.not_found"],
});
