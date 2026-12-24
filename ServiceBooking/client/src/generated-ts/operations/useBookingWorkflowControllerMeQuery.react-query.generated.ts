// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { bookingWorkflowControllerMeQuery } from "./bookingWorkflowControllerMeQuery.query.generated";
import type { AccountView } from "../booking-workflow/types/AccountView.generated";

export function useBookingWorkflowControllerMeQuery(
  options?: GeneratedQueryOptions<AccountView>,
  _config?: unknown,
) {
  return useGeneratedQuery(bookingWorkflowControllerMeQuery, undefined, options);
}
