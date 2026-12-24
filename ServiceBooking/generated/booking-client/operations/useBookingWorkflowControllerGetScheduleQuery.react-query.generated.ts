// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { bookingWorkflowControllerGetScheduleQuery } from "./bookingWorkflowControllerGetScheduleQuery.query.generated";
import type { ScheduleView } from "../booking-workflow/types/ScheduleView.generated";

export function useBookingWorkflowControllerGetScheduleQuery(
  options?: GeneratedQueryOptions<ScheduleView>,
  _config?: unknown,
) {
  return useGeneratedQuery(bookingWorkflowControllerGetScheduleQuery, undefined, options);
}
