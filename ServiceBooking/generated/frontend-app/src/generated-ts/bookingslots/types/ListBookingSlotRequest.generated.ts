// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookingslots/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { ListBookingSlotFilter } from "./ListBookingSlotFilter.generated";
import type { ListBookingSlotSort } from "./ListBookingSlotSort.generated";

export interface ListBookingSlotRequest {
  "filters": ListBookingSlotFilter[];
  "page": number;
  "pageSize": number;
  "sort": ListBookingSlotSort[];
}
export const ListBookingSlotRequestTypeKey = "Demo.ServiceBooking.Api.Contracts.ListBookingSlotRequest" as const;
