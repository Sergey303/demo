// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookingslots/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { bookingSlotControllerListQuery } from "./bookingSlotControllerListQuery.query.generated";
import type { ListBookingSlotRequest } from "../bookingslots/types/ListBookingSlotRequest.generated";
import type { ListBookingSlotResult } from "../bookingslots/types/ListBookingSlotResult.generated";

export function useBookingSlotControllerListQuery(
  input: GeneratedEndpointInput<{ request: ListBookingSlotRequest; }>,
  options?: GeneratedQueryOptions<ListBookingSlotResult>,
  _config?: unknown,
) {
  return useGeneratedQuery(bookingSlotControllerListQuery, input, options);
}
