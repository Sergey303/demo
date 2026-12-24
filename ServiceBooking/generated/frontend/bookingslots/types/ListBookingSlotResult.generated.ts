// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookingslots/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { BookingSlotDto } from "./BookingSlotDto.generated";

export interface ListBookingSlotResult {
  "items": BookingSlotDto[];
  "page": number;
  "pageSize": number;
  "totalCount": number;
}
export const ListBookingSlotResultTypeKey = "Demo.ServiceBooking.Api.Contracts.ListBookingSlotResult" as const;
