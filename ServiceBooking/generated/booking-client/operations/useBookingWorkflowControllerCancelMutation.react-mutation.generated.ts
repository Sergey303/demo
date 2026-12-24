// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedMutation } from "../runtime/reactQueryRuntime";
import type { GeneratedMutationOptions } from "../runtime/reactQueryTypes";
import { bookingWorkflowControllerCancelMutation } from "./bookingWorkflowControllerCancelMutation.mutation.generated";
import type { BookingView } from "../booking-workflow/types/BookingView.generated";

export function useBookingWorkflowControllerCancelMutation(
  options?: GeneratedMutationOptions<{ id: string; }, BookingView>,
  _config?: unknown,
) {
  return useGeneratedMutation(bookingWorkflowControllerCancelMutation, options);
}
