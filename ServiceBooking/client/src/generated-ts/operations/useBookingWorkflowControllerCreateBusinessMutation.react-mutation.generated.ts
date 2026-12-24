// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedMutation } from "../runtime/reactQueryRuntime";
import type { GeneratedMutationOptions } from "../runtime/reactQueryTypes";
import { bookingWorkflowControllerCreateBusinessMutation } from "./bookingWorkflowControllerCreateBusinessMutation.mutation.generated";
import type { BusinessView } from "../booking-workflow/types/BusinessView.generated";
import type { CreateBusinessInput } from "../booking-workflow/types/CreateBusinessInput.generated";

export function useBookingWorkflowControllerCreateBusinessMutation(
  options?: GeneratedMutationOptions<CreateBusinessInput, BusinessView>,
  _config?: unknown,
) {
  return useGeneratedMutation(bookingWorkflowControllerCreateBusinessMutation, options);
}
