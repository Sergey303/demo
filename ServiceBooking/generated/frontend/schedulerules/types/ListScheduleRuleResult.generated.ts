// ------------------------------------------------------------------------------
// GENERATED FILE - source: schedulerules/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { ScheduleRuleDto } from "./ScheduleRuleDto.generated";

export interface ListScheduleRuleResult {
  "items": ScheduleRuleDto[];
  "page": number;
  "pageSize": number;
  "totalCount": number;
}
export const ListScheduleRuleResultTypeKey = "Demo.ServiceBooking.Api.Contracts.ListScheduleRuleResult" as const;
