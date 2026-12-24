// ------------------------------------------------------------------------------
// GENERATED FILE - source: bookingaccounts/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { bookingAccountControllerListQuery } from "./bookingAccountControllerListQuery.query.generated";
import type { ListBookingAccountRequest } from "../bookingaccounts/types/ListBookingAccountRequest.generated";
import type { ListBookingAccountResult } from "../bookingaccounts/types/ListBookingAccountResult.generated";

export function useBookingAccountControllerListQuery(
  input: GeneratedEndpointInput<{ request: ListBookingAccountRequest; }>,
  options?: GeneratedQueryOptions<ListBookingAccountResult>,
  _config?: unknown,
) {
  return useGeneratedQuery(bookingAccountControllerListQuery, input, options);
}
