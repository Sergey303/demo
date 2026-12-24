// ------------------------------------------------------------------------------
// GENERATED FILE - source: schedulerules/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { scheduleRuleControllerListQuery } from "./scheduleRuleControllerListQuery.query.generated";
import type { ListScheduleRuleRequest } from "../schedulerules/types/ListScheduleRuleRequest.generated";
import type { ListScheduleRuleResult } from "../schedulerules/types/ListScheduleRuleResult.generated";

export function useScheduleRuleControllerListQuery(
  input: GeneratedEndpointInput<{ request: ListScheduleRuleRequest; }>,
  options?: GeneratedQueryOptions<ListScheduleRuleResult>,
  _config?: unknown,
) {
  return useGeneratedQuery(scheduleRuleControllerListQuery, input, options);
}
