// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { BusinessView } from "./BusinessView.generated";
import type { ScheduleRuleInput } from "./ScheduleRuleInput.generated";

export interface ScheduleView {
  "business": BusinessView;
  "rules": ScheduleRuleInput[];
}
export const ScheduleViewTypeKey = "ServiceBooking.Manual.ScheduleView" as const;
