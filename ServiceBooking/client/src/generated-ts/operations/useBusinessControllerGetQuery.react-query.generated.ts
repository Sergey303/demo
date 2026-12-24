// ------------------------------------------------------------------------------
// GENERATED FILE - source: businesses/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { businessControllerGetQuery } from "./businessControllerGetQuery.query.generated";
import type { BusinessDto } from "../businesses/types/BusinessDto.generated";

export function useBusinessControllerGetQuery(
  input: GeneratedEndpointInput<{ id: string; }>,
  options?: GeneratedQueryOptions<BusinessDto>,
  _config?: unknown,
) {
  return useGeneratedQuery(businessControllerGetQuery, input, options);
}
