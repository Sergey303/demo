// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookingaccounts/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { bookingAccountControllerGetQuery } from "./bookingAccountControllerGetQuery.query.generated";
import type { BookingAccountDto } from "../bookingaccounts/types/BookingAccountDto.generated";

export function useBookingAccountControllerGetQuery(
  input: GeneratedEndpointInput<{ id: string; }>,
  options?: GeneratedQueryOptions<BookingAccountDto>,
  _config?: unknown,
) {
  return useGeneratedQuery(bookingAccountControllerGetQuery, input, options);
}
