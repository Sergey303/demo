// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { SlotView } from "./SlotView.generated";

export interface CalendarView {
  "name": string;
  "slots": SlotView[];
  "slug": string;
  "timeZoneId": string;
}
export const CalendarViewTypeKey = "ServiceBooking.Manual.CalendarView" as const;
