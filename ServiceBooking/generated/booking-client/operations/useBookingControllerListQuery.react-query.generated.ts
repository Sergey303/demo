// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookings/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { bookingControllerListQuery } from "./bookingControllerListQuery.query.generated";
import type { ListBookingRequest } from "../bookings/types/ListBookingRequest.generated";
import type { ListBookingResult } from "../bookings/types/ListBookingResult.generated";

export function useBookingControllerListQuery(
  input: GeneratedEndpointInput<{ request: ListBookingRequest; }>,
  options?: GeneratedQueryOptions<ListBookingResult>,
  _config?: unknown,
) {
  return useGeneratedQuery(bookingControllerListQuery, input, options);
}
