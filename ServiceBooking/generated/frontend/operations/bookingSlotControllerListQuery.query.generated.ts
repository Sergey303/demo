import { defineQueryBinding } from "../runtime/queryRuntime";
import { bookingSlotControllerListTransportMetadata } from "./bookingSlotControllerListTransport.transport.generated";
import type { ListBookingSlotRequest } from "../bookingslots/types/ListBookingSlotRequest.generated";import type { ListBookingSlotResult } from "../bookingslots/types/ListBookingSlotResult.generated";
export const bookingSlotControllerListQuery = defineQueryBinding<{ request: ListBookingSlotRequest; }, ListBookingSlotResult>({
  endpointKey: "get:/api/bookingslots",
  transportMetadata: bookingSlotControllerListTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["BookingSlot.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
