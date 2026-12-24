// ------------------------------------------------------------------------------
// GENERATED FILE - source: schedulerules/endpoints.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import { useGeneratedQuery } from "../runtime/reactQueryRuntime";
import type { GeneratedEndpointInput, GeneratedQueryOptions } from "../runtime/reactQueryTypes";
import { scheduleRuleControllerGetQuery } from "./scheduleRuleControllerGetQuery.query.generated";
import type { ScheduleRuleDto } from "../schedulerules/types/ScheduleRuleDto.generated";

export function useScheduleRuleControllerGetQuery(
  input: GeneratedEndpointInput<{ id: string; }>,
  options?: GeneratedQueryOptions<ScheduleRuleDto>,
  _config?: unknown,
) {
  return useGeneratedQuery(scheduleRuleControllerGetQuery, input, options);
}
