// ------------------------------------------------------------------------------
// GENERATED FILE - source: businesses/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { ListBusinessFilter } from "./ListBusinessFilter.generated";
import type { ListBusinessSort } from "./ListBusinessSort.generated";

export interface ListBusinessRequest {
  "filters": ListBusinessFilter[];
  "page": number;
  "pageSize": number;
  "sort": ListBusinessSort[];
}
export const ListBusinessRequestTypeKey = "Demo.ServiceBooking.Api.Contracts.ListBusinessRequest" as const;
