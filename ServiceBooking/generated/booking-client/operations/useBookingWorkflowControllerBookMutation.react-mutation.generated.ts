// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedMutation } from "../runtime/reactQueryRuntime";
import type { GeneratedMutationOptions } from "../runtime/reactQueryTypes";
import { bookingWorkflowControllerBookMutation } from "./bookingWorkflowControllerBookMutation.mutation.generated";
import type { BookingView } from "../booking-workflow/types/BookingView.generated";
import type { CreateBookingInput } from "../booking-workflow/types/CreateBookingInput.generated";

export function useBookingWorkflowControllerBookMutation(
  options?: GeneratedMutationOptions<{ slug: string; body: CreateBookingInput; }, BookingView>,
  _config?: unknown,
) {
  return useGeneratedMutation(bookingWorkflowControllerBookMutation, options);
}
