// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { bookingWorkflowControllerOwnerBookingsQuery } from "./bookingWorkflowControllerOwnerBookingsQuery.query.generated";
import type { OwnerBookingList } from "../booking-workflow/types/OwnerBookingList.generated";

export function useBookingWorkflowControllerOwnerBookingsQuery(
  options?: GeneratedQueryOptions<OwnerBookingList>,
  _config?: unknown,
) {
  return useGeneratedQuery(bookingWorkflowControllerOwnerBookingsQuery, undefined, options);
}
