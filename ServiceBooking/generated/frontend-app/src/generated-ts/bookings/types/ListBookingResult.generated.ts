// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookings/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { BookingDto } from "./BookingDto.generated";

export interface ListBookingResult {
  "items": BookingDto[];
  "page": number;
  "pageSize": number;
  "totalCount": number;
}
export const ListBookingResultTypeKey = "Demo.ServiceBooking.Api.Contracts.ListBookingResult" as const;
