// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookingslots/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { bookingSlotControllerGetQuery } from "./bookingSlotControllerGetQuery.query.generated";
import type { BookingSlotDto } from "../bookingslots/types/BookingSlotDto.generated";

export function useBookingSlotControllerGetQuery(
  input: GeneratedEndpointInput<{ id: string; }>,
  options?: GeneratedQueryOptions<BookingSlotDto>,
  _config?: unknown,
) {
  return useGeneratedQuery(bookingSlotControllerGetQuery, input, options);
}
