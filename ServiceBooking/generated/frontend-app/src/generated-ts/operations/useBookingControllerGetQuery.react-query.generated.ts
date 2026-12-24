// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookings/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { bookingControllerGetQuery } from "./bookingControllerGetQuery.query.generated";
import type { BookingDto } from "../bookings/types/BookingDto.generated";

export function useBookingControllerGetQuery(
  input: GeneratedEndpointInput<{ id: string; }>,
  options?: GeneratedQueryOptions<BookingDto>,
  _config?: unknown,
) {
  return useGeneratedQuery(bookingControllerGetQuery, input, options);
}
