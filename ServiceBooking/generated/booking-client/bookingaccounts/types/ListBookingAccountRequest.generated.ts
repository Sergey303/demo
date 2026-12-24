// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookingaccounts/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { ListBookingAccountFilter } from "./ListBookingAccountFilter.generated";
import type { ListBookingAccountSort } from "./ListBookingAccountSort.generated";

export interface ListBookingAccountRequest {
  "filters": ListBookingAccountFilter[];
  "page": number;
  "pageSize": number;
  "sort": ListBookingAccountSort[];
}
export const ListBookingAccountRequestTypeKey = "Demo.ServiceBooking.Api.Contracts.ListBookingAccountRequest" as const;
