// ------------------------------------------------------------------------------
// GENERATED FILE - source: auth/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedMutation } from "../runtime/reactQueryRuntime";
import type { GeneratedMutationOptions } from "../runtime/reactQueryTypes";
import { phoneAuthControllerVerifyCodeMutation } from "./phoneAuthControllerVerifyCodeMutation.mutation.generated";
import type { AuthResponse } from "../auth/types/AuthResponse.generated";
import type { PhoneVerifyRequest } from "../auth/types/PhoneVerifyRequest.generated";

export function usePhoneAuthControllerVerifyCodeMutation(
  options?: GeneratedMutationOptions<PhoneVerifyRequest, AuthResponse>,
  _config?: unknown,
) {
  return useGeneratedMutation(phoneAuthControllerVerifyCodeMutation, options);
}
