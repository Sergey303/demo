// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookingaccounts/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { BookingAccountDto } from "./BookingAccountDto.generated";

export interface ListBookingAccountResult {
  "items": BookingAccountDto[];
  "page": number;
  "pageSize": number;
  "totalCount": number;
}
export const ListBookingAccountResultTypeKey = "Demo.ServiceBooking.Api.Contracts.ListBookingAccountResult" as const;
