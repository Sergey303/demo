// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedMutation } from "../runtime/reactQueryRuntime";
import type { GeneratedMutationOptions } from "../runtime/reactQueryTypes";
import { bookingWorkflowControllerPutScheduleMutation } from "./bookingWorkflowControllerPutScheduleMutation.mutation.generated";
import type { ScheduleInput } from "../booking-workflow/types/ScheduleInput.generated";
import type { ScheduleView } from "../booking-workflow/types/ScheduleView.generated";

export function useBookingWorkflowControllerPutScheduleMutation(
  options?: GeneratedMutationOptions<ScheduleInput, ScheduleView>,
  _config?: unknown,
) {
  return useGeneratedMutation(bookingWorkflowControllerPutScheduleMutation, options);
}
