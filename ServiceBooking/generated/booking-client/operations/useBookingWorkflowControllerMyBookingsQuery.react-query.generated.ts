// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { bookingWorkflowControllerMyBookingsQuery } from "./bookingWorkflowControllerMyBookingsQuery.query.generated";
import type { ClientBookingList } from "../booking-workflow/types/ClientBookingList.generated";

export function useBookingWorkflowControllerMyBookingsQuery(
  options?: GeneratedQueryOptions<ClientBookingList>,
  _config?: unknown,
) {
  return useGeneratedQuery(bookingWorkflowControllerMyBookingsQuery, undefined, options);
}
