import { defineQueryBinding } from "../runtime/queryRuntime";
import { bookingSlotControllerGetTransportMetadata } from "./bookingSlotControllerGetTransport.transport.generated";
import type { BookingSlotDto } from "../bookingslots/types/BookingSlotDto.generated";
export const bookingSlotControllerGetQuery = defineQueryBinding<{ id: string; }, BookingSlotDto>({
  endpointKey: "get:/api/bookingslots/{id}",
  transportMetadata: bookingSlotControllerGetTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["BookingSlot.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: ["booking.slot.not_found"],
});
