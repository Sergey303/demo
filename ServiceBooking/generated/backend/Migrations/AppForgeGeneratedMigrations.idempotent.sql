CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "__AppForgeRestMutationReceipts" (
        "Id" uuid NOT NULL,
        "SubjectKey" character varying(300) NOT NULL,
        "EndpointKey" character varying(500) NOT NULL,
        "IdempotencyKey" character varying(200) NOT NULL,
        "RequestFingerprint" character varying(64) NOT NULL,
        "ResponseJson" text,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK___AppForgeRestMutationReceipts" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "AccountRecoveryAttempts" (
        "Id" uuid NOT NULL,
        "EmailHash" character varying(128) NOT NULL,
        "IpHash" character varying(128) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_AccountRecoveryAttempts" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "AppUserRoles" (
        "Id" uuid NOT NULL,
        "AppUserId" uuid NOT NULL,
        "RoleId" uuid NOT NULL,
        CONSTRAINT "PK_AppUserRoles" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "AppUsers" (
        "Id" uuid NOT NULL,
        "Email" character varying(320) NOT NULL,
        "UserName" character varying(200) NOT NULL,
        "PasswordHash" character varying(1000) NOT NULL,
        "EmailConfirmed" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "MustChangePassword" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "UpdatedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_AppUsers" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "AppUserSessions" (
        "Id" uuid NOT NULL,
        "AppUserId" uuid NOT NULL,
        "AccessTokenHash" character varying(128) NOT NULL,
        "RefreshTokenHash" character varying(128) NOT NULL,
        "AccessTokenExpiresAtUtc" timestamp with time zone NOT NULL,
        "RefreshTokenExpiresAtUtc" timestamp with time zone NOT NULL,
        "RevokedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_AppUserSessions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "AuthLoginAttempts" (
        "Id" uuid NOT NULL,
        "LoginHash" character varying(128) NOT NULL,
        "IpHash" character varying(128) NOT NULL,
        "Succeeded" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_AuthLoginAttempts" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "BookingAccounts" (
        "Id" uuid NOT NULL,
        "FirstName" character varying(80) NOT NULL,
        "LastName" character varying(80) NOT NULL,
        "Phone" character varying(20) NOT NULL,
        "CreationTime" timestamp with time zone NOT NULL,
        "CreatorId" uuid,
        "CreatorPositionId" uuid,
        "LastModificationTime" timestamp with time zone,
        "LastModifierId" uuid,
        "LastModifierPositionId" uuid,
        "IsDeleted" boolean NOT NULL DEFAULT FALSE,
        "DeletionTime" timestamp with time zone,
        "DeleterId" uuid,
        "DeleterPositionId" uuid,
        "FirstNameSearch" character varying(80) NOT NULL,
        "LastNameSearch" character varying(80) NOT NULL,
        "PhoneSearch" character varying(20) NOT NULL,
        CONSTRAINT "PK_BookingAccounts" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_BookingAccounts_FirstName_Standard" CHECK (LENGTH("FirstName") <= 80),
        CONSTRAINT "CK_BookingAccounts_LastName_Standard" CHECK (LENGTH("LastName") <= 80),
        CONSTRAINT "CK_BookingAccounts_Phone_Standard" CHECK (LENGTH("Phone") <= 20)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "EmailConfirmationTokens" (
        "Id" uuid NOT NULL,
        "AppUserId" uuid NOT NULL,
        "TokenHash" character varying(128) NOT NULL,
        "ExpiresAtUtc" timestamp with time zone NOT NULL,
        "UsedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_EmailConfirmationTokens" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "IdentityAuditLogs" (
        "Id" uuid NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "Action" character varying(120) NOT NULL,
        "ActorUserId" uuid,
        "ActorEmail" character varying(320) NOT NULL,
        "TargetUserId" uuid,
        "TargetEmail" character varying(320) NOT NULL,
        "Details" character varying(1000) NOT NULL,
        CONSTRAINT "PK_IdentityAuditLogs" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "PasswordResetTokens" (
        "Id" uuid NOT NULL,
        "AppUserId" uuid NOT NULL,
        "TokenHash" character varying(128) NOT NULL,
        "ExpiresAtUtc" timestamp with time zone NOT NULL,
        "UsedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_PasswordResetTokens" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "Permissions" (
        "Id" uuid NOT NULL,
        "Code" character varying(200) NOT NULL,
        "Name" character varying(200) NOT NULL,
        CONSTRAINT "PK_Permissions" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_Permissions_Code_Standard" CHECK (LENGTH("Code") <= 200),
        CONSTRAINT "CK_Permissions_Name_Standard" CHECK (LENGTH("Name") <= 200)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "PublicRegistrationAttempts" (
        "Id" uuid NOT NULL,
        "EmailHash" character varying(128) NOT NULL,
        "IpHash" character varying(128) NOT NULL,
        "Succeeded" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_PublicRegistrationAttempts" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "Roles" (
        "Id" uuid NOT NULL,
        "Code" character varying(128) NOT NULL,
        "Name" character varying(200) NOT NULL,
        CONSTRAINT "PK_Roles" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_Roles_Code_Standard" CHECK (LENGTH("Code") <= 128),
        CONSTRAINT "CK_Roles_Name_Standard" CHECK (LENGTH("Name") <= 200)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "UserInvitations" (
        "Id" uuid NOT NULL,
        "Email" character varying(320) NOT NULL,
        "TokenHash" character varying(128) NOT NULL,
        "RoleCodes" character varying(1000) NOT NULL,
        "ExpiresAtUtc" timestamp with time zone NOT NULL,
        "AcceptedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_UserInvitations" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "Businesses" (
        "Id" uuid NOT NULL,
        "OwnerAccountId" uuid NOT NULL,
        "Name" character varying(140),
        "Slug" character varying(80) NOT NULL,
        "TimeZoneId" character varying(80) NOT NULL,
        "CreationTime" timestamp with time zone NOT NULL,
        "CreatorId" uuid,
        "CreatorPositionId" uuid,
        "LastModificationTime" timestamp with time zone,
        "LastModifierId" uuid,
        "LastModifierPositionId" uuid,
        "IsDeleted" boolean NOT NULL DEFAULT FALSE,
        "DeletionTime" timestamp with time zone,
        "DeleterId" uuid,
        "DeleterPositionId" uuid,
        "NameSearch" character varying(140) NOT NULL,
        "SlugSearch" character varying(80) NOT NULL,
        "TimeZoneIdSearch" character varying(80) NOT NULL,
        CONSTRAINT "PK_Businesses" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_Businesses_Name_Standard" CHECK ("Name" IS NULL OR (LENGTH("Name") <= 140)),
        CONSTRAINT "CK_Businesses_Slug_Standard" CHECK (LENGTH("Slug") <= 80),
        CONSTRAINT "CK_Businesses_TimeZoneId_Standard" CHECK (LENGTH("TimeZoneId") <= 80),
        CONSTRAINT "FK_Businesses_BookingAccounts_OwnerAccountId" FOREIGN KEY ("OwnerAccountId") REFERENCES "BookingAccounts" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "RolePermissions" (
        "Id" uuid NOT NULL,
        "RoleId" uuid NOT NULL,
        "PermissionId" uuid NOT NULL,
        CONSTRAINT "PK_RolePermissions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RolePermissions_Permissions_PermissionId" FOREIGN KEY ("PermissionId") REFERENCES "Permissions" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_RolePermissions_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "Roles" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "BookingSlots" (
        "Id" uuid NOT NULL,
        "BusinessId" uuid NOT NULL,
        "StartsAtUtc" timestamp with time zone NOT NULL,
        "Capacity" integer NOT NULL,
        "Mode" character varying(16) NOT NULL,
        "IsOpen" boolean NOT NULL,
        "CreationTime" timestamp with time zone NOT NULL,
        "CreatorId" uuid,
        "CreatorPositionId" uuid,
        "LastModificationTime" timestamp with time zone,
        "LastModifierId" uuid,
        "LastModifierPositionId" uuid,
        "IsDeleted" boolean NOT NULL DEFAULT FALSE,
        "DeletionTime" timestamp with time zone,
        "DeleterId" uuid,
        "DeleterPositionId" uuid,
        "ModeSearch" character varying(16) NOT NULL,
        CONSTRAINT "PK_BookingSlots" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_BookingSlots_Mode_Standard" CHECK (LENGTH("Mode") <= 16),
        CONSTRAINT "FK_BookingSlots_Businesses_BusinessId" FOREIGN KEY ("BusinessId") REFERENCES "Businesses" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "ScheduleRules" (
        "Id" uuid NOT NULL,
        "BusinessId" uuid NOT NULL,
        "Weekday" integer NOT NULL,
        "StartMinute" integer NOT NULL,
        "EndMinute" integer NOT NULL,
        "Capacity" integer NOT NULL,
        "Mode" character varying(16) NOT NULL,
        "CreationTime" timestamp with time zone NOT NULL,
        "CreatorId" uuid,
        "CreatorPositionId" uuid,
        "LastModificationTime" timestamp with time zone,
        "LastModifierId" uuid,
        "LastModifierPositionId" uuid,
        "IsDeleted" boolean NOT NULL DEFAULT FALSE,
        "DeletionTime" timestamp with time zone,
        "DeleterId" uuid,
        "DeleterPositionId" uuid,
        "ModeSearch" character varying(16) NOT NULL,
        CONSTRAINT "PK_ScheduleRules" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_ScheduleRules_Mode_Standard" CHECK (LENGTH("Mode") <= 16),
        CONSTRAINT "FK_ScheduleRules_Businesses_BusinessId" FOREIGN KEY ("BusinessId") REFERENCES "Businesses" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "Bookings" (
        "Id" uuid NOT NULL,
        "SlotId" uuid NOT NULL,
        "ClientAccountId" uuid NOT NULL,
        "Status" character varying(20) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CancelledAtUtc" timestamp with time zone,
        "CreationTime" timestamp with time zone NOT NULL,
        "CreatorId" uuid,
        "CreatorPositionId" uuid,
        "LastModificationTime" timestamp with time zone,
        "LastModifierId" uuid,
        "LastModifierPositionId" uuid,
        "IsDeleted" boolean NOT NULL DEFAULT FALSE,
        "DeletionTime" timestamp with time zone,
        "DeleterId" uuid,
        "DeleterPositionId" uuid,
        "StatusSearch" character varying(20) NOT NULL,
        CONSTRAINT "PK_Bookings" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_Bookings_Status_Standard" CHECK (LENGTH("Status") <= 20),
        CONSTRAINT "FK_Bookings_BookingAccounts_ClientAccountId" FOREIGN KEY ("ClientAccountId") REFERENCES "BookingAccounts" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Bookings_BookingSlots_SlotId" FOREIGN KEY ("SlotId") REFERENCES "BookingSlots" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE TABLE "WebhookDeliveries" (
        "Id" uuid NOT NULL,
        "BookingId" uuid NOT NULL,
        "EventType" character varying(50) NOT NULL,
        "Status" character varying(20) NOT NULL,
        "PayloadJson" character varying(4000) NOT NULL,
        "Attempts" integer NOT NULL,
        "NextAttemptAtUtc" timestamp with time zone NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreationTime" timestamp with time zone NOT NULL,
        "CreatorId" uuid,
        "CreatorPositionId" uuid,
        "LastModificationTime" timestamp with time zone,
        "LastModifierId" uuid,
        "LastModifierPositionId" uuid,
        "IsDeleted" boolean NOT NULL DEFAULT FALSE,
        "DeletionTime" timestamp with time zone,
        "DeleterId" uuid,
        "DeleterPositionId" uuid,
        "EventTypeSearch" character varying(50) NOT NULL,
        "StatusSearch" character varying(20) NOT NULL,
        "PayloadJsonSearch" character varying(4000) NOT NULL,
        CONSTRAINT "PK_WebhookDeliveries" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_WebhookDeliveries_EventType_Standard" CHECK (LENGTH("EventType") <= 50),
        CONSTRAINT "CK_WebhookDeliveries_PayloadJson_Standard" CHECK (LENGTH("PayloadJson") <= 4000),
        CONSTRAINT "CK_WebhookDeliveries_Status_Standard" CHECK (LENGTH("Status") <= 20),
        CONSTRAINT "FK_WebhookDeliveries_Bookings_BookingId" FOREIGN KEY ("BookingId") REFERENCES "Bookings" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX___AppForgeRestMutationReceipts_CreatedAtUtc" ON "__AppForgeRestMutationReceipts" ("CreatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX___AppForgeRestMutationReceipts_Subject_Endpoint_Idempotency" ON "__AppForgeRestMutationReceipts" ("SubjectKey", "EndpointKey", "IdempotencyKey");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_AccountRecoveryAttempts_CreatedAtUtc" ON "AccountRecoveryAttempts" ("CreatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_AccountRecoveryAttempts_EmailHash" ON "AccountRecoveryAttempts" ("EmailHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_AccountRecoveryAttempts_IpHash" ON "AccountRecoveryAttempts" ("IpHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX_AppUserRoles_AppUserId_RoleId" ON "AppUserRoles" ("AppUserId", "RoleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX_AppUsers_Email" ON "AppUsers" ("Email");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX_AppUsers_UserName" ON "AppUsers" ("UserName");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX_AppUserSessions_AccessTokenHash" ON "AppUserSessions" ("AccessTokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_AppUserSessions_AppUserId" ON "AppUserSessions" ("AppUserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX_AppUserSessions_RefreshTokenHash" ON "AppUserSessions" ("RefreshTokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_AuthLoginAttempts_CreatedAtUtc" ON "AuthLoginAttempts" ("CreatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_AuthLoginAttempts_IpHash" ON "AuthLoginAttempts" ("IpHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_AuthLoginAttempts_LoginHash" ON "AuthLoginAttempts" ("LoginHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_BookingAccounts_FirstNameSearch" ON "BookingAccounts" ("FirstNameSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_BookingAccounts_IsDeleted" ON "BookingAccounts" ("IsDeleted");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_BookingAccounts_LastNameSearch" ON "BookingAccounts" ("LastNameSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_BookingAccounts_PhoneSearch" ON "BookingAccounts" ("PhoneSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "UX_BookingAccounts_Phone" ON "BookingAccounts" ("Phone");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_Bookings_Client" ON "Bookings" ("ClientAccountId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_Bookings_IsDeleted" ON "Bookings" ("IsDeleted");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_Bookings_StatusSearch" ON "Bookings" ("StatusSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "UX_Bookings_Slot_Client" ON "Bookings" ("SlotId", "ClientAccountId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_BookingSlots_IsDeleted" ON "BookingSlots" ("IsDeleted");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_BookingSlots_ModeSearch" ON "BookingSlots" ("ModeSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "UX_BookingSlots_Business_Start" ON "BookingSlots" ("BusinessId", "StartsAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_Businesses_IsDeleted" ON "Businesses" ("IsDeleted");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_Businesses_NameSearch" ON "Businesses" ("NameSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_Businesses_SlugSearch" ON "Businesses" ("SlugSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_Businesses_TimeZoneIdSearch" ON "Businesses" ("TimeZoneIdSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "UX_Businesses_OwnerAccount" ON "Businesses" ("OwnerAccountId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "UX_Businesses_Slug" ON "Businesses" ("Slug");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_EmailConfirmationTokens_AppUserId" ON "EmailConfirmationTokens" ("AppUserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX_EmailConfirmationTokens_TokenHash" ON "EmailConfirmationTokens" ("TokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_IdentityAuditLogs_Action" ON "IdentityAuditLogs" ("Action");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_IdentityAuditLogs_ActorUserId" ON "IdentityAuditLogs" ("ActorUserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_IdentityAuditLogs_CreatedAtUtc" ON "IdentityAuditLogs" ("CreatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_IdentityAuditLogs_TargetUserId" ON "IdentityAuditLogs" ("TargetUserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_PasswordResetTokens_AppUserId" ON "PasswordResetTokens" ("AppUserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX_PasswordResetTokens_TokenHash" ON "PasswordResetTokens" ("TokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX_Permissions_Code" ON "Permissions" ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_PublicRegistrationAttempts_CreatedAtUtc" ON "PublicRegistrationAttempts" ("CreatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_PublicRegistrationAttempts_EmailHash" ON "PublicRegistrationAttempts" ("EmailHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_PublicRegistrationAttempts_IpHash" ON "PublicRegistrationAttempts" ("IpHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_RolePermissions_PermissionId" ON "RolePermissions" ("PermissionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX_RolePermissions_RoleId_PermissionId" ON "RolePermissions" ("RoleId", "PermissionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX_Roles_Code" ON "Roles" ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_ScheduleRules_Business_Weekday" ON "ScheduleRules" ("BusinessId", "Weekday");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_ScheduleRules_IsDeleted" ON "ScheduleRules" ("IsDeleted");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_ScheduleRules_ModeSearch" ON "ScheduleRules" ("ModeSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_UserInvitations_Email" ON "UserInvitations" ("Email");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE UNIQUE INDEX "IX_UserInvitations_TokenHash" ON "UserInvitations" ("TokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_WebhookDeliveries_BookingId" ON "WebhookDeliveries" ("BookingId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_WebhookDeliveries_EventTypeSearch" ON "WebhookDeliveries" ("EventTypeSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_WebhookDeliveries_IsDeleted" ON "WebhookDeliveries" ("IsDeleted");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_WebhookDeliveries_PayloadJsonSearch" ON "WebhookDeliveries" ("PayloadJsonSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_WebhookDeliveries_Status_NextAttempt" ON "WebhookDeliveries" ("Status", "NextAttemptAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    CREATE INDEX "IX_WebhookDeliveries_StatusSearch" ON "WebhookDeliveries" ("StatusSearch");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261224100100_AppForgeGeneratedInitial') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261224100100_AppForgeGeneratedInitial', '10.0.0');
    END IF;
END $EF$;
COMMIT;
