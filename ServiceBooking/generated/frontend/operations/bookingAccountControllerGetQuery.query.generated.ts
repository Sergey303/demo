import { defineQueryBinding } from "../runtime/queryRuntime";
import { bookingAccountControllerGetTransportMetadata } from "./bookingAccountControllerGetTransport.transport.generated";
import type { BookingAccountDto } from "../bookingaccounts/types/BookingAccountDto.generated";
export const bookingAccountControllerGetQuery = defineQueryBinding<{ id: string; }, BookingAccountDto>({
  endpointKey: "get:/api/bookingaccounts/{id}",
  transportMetadata: bookingAccountControllerGetTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["BookingAccount.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: ["booking.account.not_found"],
});
