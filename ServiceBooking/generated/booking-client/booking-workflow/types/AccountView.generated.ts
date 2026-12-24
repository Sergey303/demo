// ------------------------------------------------------------------------------
// GENERATED FILE - source: booking-workflow/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { BusinessView } from "./BusinessView.generated";

export interface AccountView {
  "business"?: BusinessView | null;
  "firstName": string;
  "id": string;
  "lastName": string;
  "phone": string;
}
export const AccountViewTypeKey = "ServiceBooking.Manual.AccountView" as const;
