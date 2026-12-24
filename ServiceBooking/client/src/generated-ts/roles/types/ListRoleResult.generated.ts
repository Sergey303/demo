// ------------------------------------------------------------------------------
// GENERATED FILE - source: roles/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { RoleDto } from "./RoleDto.generated";

export interface ListRoleResult {
  "items": RoleDto[];
  "page": number;
  "pageSize": number;
  "totalCount": number;
}
export const ListRoleResultTypeKey = "Demo.ServiceBooking.Api.Contracts.ListRoleResult" as const;
