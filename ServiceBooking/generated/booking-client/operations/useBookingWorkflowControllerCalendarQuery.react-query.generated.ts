// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { bookingWorkflowControllerCalendarQuery } from "./bookingWorkflowControllerCalendarQuery.query.generated";
import type { CalendarView } from "../booking-workflow/types/CalendarView.generated";

export function useBookingWorkflowControllerCalendarQuery(
  input: GeneratedEndpointInput<{ slug: string; }>,
  options?: GeneratedQueryOptions<CalendarView>,
  _config?: unknown,
) {
  return useGeneratedQuery(bookingWorkflowControllerCalendarQuery, input, options);
}
