// ------------------------------------------------------------------------------
// GENERATED FILE - source: schedulerules/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { ListScheduleRuleFilter } from "./ListScheduleRuleFilter.generated";
import type { ListScheduleRuleSort } from "./ListScheduleRuleSort.generated";

export interface ListScheduleRuleRequest {
  "filters": ListScheduleRuleFilter[];
  "page": number;
  "pageSize": number;
  "sort": ListScheduleRuleSort[];
}
export const ListScheduleRuleRequestTypeKey = "Demo.ServiceBooking.Api.Contracts.ListScheduleRuleRequest" as const;
