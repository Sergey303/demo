// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookings/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { ListBookingFilter } from "./ListBookingFilter.generated";
import type { ListBookingSort } from "./ListBookingSort.generated";

export interface ListBookingRequest {
  "filters": ListBookingFilter[];
  "page": number;
  "pageSize": number;
  "sort": ListBookingSort[];
}
export const ListBookingRequestTypeKey = "Demo.ServiceBooking.Api.Contracts.ListBookingRequest" as const;
