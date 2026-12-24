import { defineQueryBinding } from "../runtime/queryRuntime";
import { bookingAccountControllerListTransportMetadata } from "./bookingAccountControllerListTransport.transport.generated";
import type { ListBookingAccountRequest } from "../bookingaccounts/types/ListBookingAccountRequest.generated";import type { ListBookingAccountResult } from "../bookingaccounts/types/ListBookingAccountResult.generated";
export const bookingAccountControllerListQuery = defineQueryBinding<{ request: ListBookingAccountRequest; }, ListBookingAccountResult>({
  endpointKey: "get:/api/bookingaccounts",
  transportMetadata: bookingAccountControllerListTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["BookingAccount.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
