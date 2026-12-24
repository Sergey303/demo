// ------------------------------------------------------------------------------
// GENERATED FILE - source: auth/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedMutation } from "../runtime/reactQueryRuntime";
import type { GeneratedMutationOptions } from "../runtime/reactQueryTypes";
import { phoneAuthControllerRequestCodeMutation } from "./phoneAuthControllerRequestCodeMutation.mutation.generated";
import type { PhoneCodeRequest } from "../auth/types/PhoneCodeRequest.generated";
import type { PhoneCodeResponse } from "../auth/types/PhoneCodeResponse.generated";

export function usePhoneAuthControllerRequestCodeMutation(
  options?: GeneratedMutationOptions<PhoneCodeRequest, PhoneCodeResponse>,
  _config?: unknown,
) {
  return useGeneratedMutation(phoneAuthControllerRequestCodeMutation, options);
}
