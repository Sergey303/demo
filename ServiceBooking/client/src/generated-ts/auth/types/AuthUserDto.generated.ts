// ------------------------------------------------------------------------------
// GENERATED FILE - source: auth/types.json
// DO NOT EDIT MANUALLY.
// ------------------------------------------------------------------------------

export interface AuthUserDto {
  "email": string;
  "emailConfirmed": boolean;
  "id": string;
  "mustChangePassword": boolean;
  "permissions": string[];
  "roles": string[];
  "userName": string;
}
export const AuthUserDtoTypeKey = "Demo.ServiceBooking.Api.Contracts.AuthUserDto" as const;
