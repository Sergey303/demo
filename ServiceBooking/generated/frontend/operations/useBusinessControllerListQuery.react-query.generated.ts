// ------------------------------------------------------------------------------
// GENERATED FILE - source: businesses/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { businessControllerListQuery } from "./businessControllerListQuery.query.generated";
import type { ListBusinessRequest } from "../businesses/types/ListBusinessRequest.generated";
import type { ListBusinessResult } from "../businesses/types/ListBusinessResult.generated";

export function useBusinessControllerListQuery(
  input: GeneratedEndpointInput<{ request: ListBusinessRequest; }>,
  options?: GeneratedQueryOptions<ListBusinessResult>,
  _config?: unknown,
) {
  return useGeneratedQuery(businessControllerListQuery, input, options);
}
