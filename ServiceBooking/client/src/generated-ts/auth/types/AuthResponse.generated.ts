// ------------------------------------------------------------------------------
// GENERATED FILE - source: auth/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

import type { AuthUserDto } from "./AuthUserDto.generated";

export interface AuthResponse {
  "accessToken": string;
  "expiresAtUtc": string;
  "refreshToken": string;
  "user": AuthUserDto;
}
export const AuthResponseTypeKey = "Demo.ServiceBooking.Api.Contracts.AuthResponse" as const;
