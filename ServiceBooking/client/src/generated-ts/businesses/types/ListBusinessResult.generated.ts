// ------------------------------------------------------------------------------
// GENERATED FILE - source: businesses/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { BusinessDto } from "./BusinessDto.generated";

export interface ListBusinessResult {
  "items": BusinessDto[];
  "page": number;
  "pageSize": number;
  "totalCount": number;
}
export const ListBusinessResultTypeKey = "Demo.ServiceBooking.Api.Contracts.ListBusinessResult" as const;
