#nullable enable

using Demo.ServiceBooking;
using Microsoft.EntityFrameworkCore;

namespace Demo.ServiceBooking.Persistence;

internal static class PreviewSeedData
{
    public static async Task SeedAsync(
        ServiceBookingDbContext db,
        CancellationToken cancellationToken = default)
    {
        var roleAdmin = new Role
        {
            Id = Guid.Parse("51d1a9a0-0203-5c3e-83ed-0aae24a61d6d"),
            Code = "Admin",
            Name = "Admin",
        };

        var permissionBookingAccountRead = new Permission
        {
            Id = Guid.Parse("ae462798-6bbc-5c96-b8c6-08700eca3418"),
            Code = "BookingAccount.Read",
            Name = "BookingAccount Read",
        };

        var permissionBusinessRead = new Permission
        {
            Id = Guid.Parse("5a9f155f-a55f-56ea-b07b-86c62f4a66a9"),
            Code = "Business.Read",
            Name = "Business Read",
        };

        var permissionScheduleRuleRead = new Permission
        {
            Id = Guid.Parse("ce6cc306-595d-592d-a650-cb310cd27b0c"),
            Code = "ScheduleRule.Read",
            Name = "ScheduleRule Read",
        };

        var permissionBookingSlotRead = new Permission
        {
            Id = Guid.Parse("388cc84b-9f06-5121-83fc-f2f9209bf8b7"),
            Code = "BookingSlot.Read",
            Name = "BookingSlot Read",
        };

        var permissionBookingRead = new Permission
        {
            Id = Guid.Parse("23ce2152-de8e-566e-9202-698e810aa588"),
            Code = "Booking.Read",
            Name = "Booking Read",
        };

        var permissionWebhookDeliveryRead = new Permission
        {
            Id = Guid.Parse("dc150549-a539-5a68-9c66-b5f0d5e12916"),
            Code = "WebhookDelivery.Read",
            Name = "WebhookDelivery Read",
        };

        var rolePermissionAdminBookingAccountRead = new RolePermission
        {
            Id = Guid.Parse("30572be7-1827-50de-abb3-31b8224581d8"),
            RoleId = Guid.Parse("51d1a9a0-0203-5c3e-83ed-0aae24a61d6d"),
            PermissionId = Guid.Parse("ae462798-6bbc-5c96-b8c6-08700eca3418"),
        };

        var rolePermissionAdminBusinessRead = new RolePermission
        {
            Id = Guid.Parse("940e84e8-0493-5598-8dc3-0c72cec08b00"),
            RoleId = Guid.Parse("51d1a9a0-0203-5c3e-83ed-0aae24a61d6d"),
            PermissionId = Guid.Parse("5a9f155f-a55f-56ea-b07b-86c62f4a66a9"),
        };

        var rolePermissionAdminScheduleRuleRead = new RolePermission
        {
            Id = Guid.Parse("bbcc5fd1-ee07-5857-98a2-9ae5fe914df6"),
            RoleId = Guid.Parse("51d1a9a0-0203-5c3e-83ed-0aae24a61d6d"),
            PermissionId = Guid.Parse("ce6cc306-595d-592d-a650-cb310cd27b0c"),
        };

        var rolePermissionAdminBookingSlotRead = new RolePermission
        {
            Id = Guid.Parse("f5768d5a-8ee1-53d2-976c-1e1ea1375041"),
            RoleId = Guid.Parse("51d1a9a0-0203-5c3e-83ed-0aae24a61d6d"),
            PermissionId = Guid.Parse("388cc84b-9f06-5121-83fc-f2f9209bf8b7"),
        };

        var rolePermissionAdminBookingRead = new RolePermission
        {
            Id = Guid.Parse("84fcdf51-914b-5413-8288-1107397c0694"),
            RoleId = Guid.Parse("51d1a9a0-0203-5c3e-83ed-0aae24a61d6d"),
            PermissionId = Guid.Parse("23ce2152-de8e-566e-9202-698e810aa588"),
        };

        var rolePermissionAdminWebhookDeliveryRead = new RolePermission
        {
            Id = Guid.Parse("2f15d0ba-ac1e-594c-b0b7-07ceeddf610f"),
            RoleId = Guid.Parse("51d1a9a0-0203-5c3e-83ed-0aae24a61d6d"),
            PermissionId = Guid.Parse("dc150549-a539-5a68-9c66-b5f0d5e12916"),
        };


        var bookingAccount = new BookingAccount
        {
            Id = Guid.Parse("b35ebf79-9e16-5bc7-9b4b-c7bd953411aa"),
            FirstName = "BookingAccount FirstName",
            LastName = "BookingAccount LastName",
            Phone = "+10000000000",
            CreationTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            CreatorId = null,
            LastModificationTime = null,
            LastModifierId = null,
            IsDeleted = false,
            DeletionTime = null,
            DeleterId = null,
            FirstNameSearch = NormalizeSearchValue("BookingAccount FirstName"),
            LastNameSearch = NormalizeSearchValue("BookingAccount LastName"),
            PhoneSearch = NormalizeSearchValue("+10000000000"),
        };

        var business = new Business
        {
            Id = Guid.Parse("2b46c4c5-cb0d-549a-93a4-4df2e79a7cbc"),
            OwnerAccountId = Guid.Parse("b35ebf79-9e16-5bc7-9b4b-c7bd953411aa"),
            Name = "Business Name",
            Slug = "Business Slug",
            TimeZoneId = "Business TimeZoneId",
            CreationTime = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            CreatorId = null,
            LastModificationTime = null,
            LastModifierId = null,
            IsDeleted = false,
            DeletionTime = null,
            DeleterId = null,
            NameSearch = NormalizeSearchValue("Business Name"),
            SlugSearch = NormalizeSearchValue("Business Slug"),
            TimeZoneIdSearch = NormalizeSearchValue("Business TimeZoneId"),
        };

        var scheduleRule = new ScheduleRule
        {
            Id = Guid.Parse("99ebf32d-01b5-5a8b-94f5-6a29bfc46d8e"),
            BusinessId = Guid.Parse("2b46c4c5-cb0d-549a-93a4-4df2e79a7cbc"),
            Weekday = 3,
            StartMinute = 3,
            EndMinute = 3,
            Capacity = 3,
            Mode = "ScheduleRule Mode",
            CreationTime = new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc),
            CreatorId = null,
            LastModificationTime = null,
            LastModifierId = null,
            IsDeleted = false,
            DeletionTime = null,
            DeleterId = null,
            ModeSearch = NormalizeSearchValue("ScheduleRule Mode"),
        };

        var bookingSlot = new BookingSlot
        {
            Id = Guid.Parse("fdb58e8f-1788-5063-8260-c3e592d9a16f"),
            BusinessId = Guid.Parse("2b46c4c5-cb0d-549a-93a4-4df2e79a7cbc"),
            StartsAtUtc = default,
            Capacity = 4,
            Mode = "BookingSlot Mode",
            IsOpen = false,
            CreationTime = new DateTime(2026, 1, 4, 0, 0, 0, DateTimeKind.Utc),
            CreatorId = null,
            LastModificationTime = null,
            LastModifierId = null,
            IsDeleted = false,
            DeletionTime = null,
            DeleterId = null,
            ModeSearch = NormalizeSearchValue("BookingSlot Mode"),
        };

        var booking = new Booking
        {
            Id = Guid.Parse("524989b8-733b-50a7-b023-41030f13572a"),
            SlotId = Guid.Parse("fdb58e8f-1788-5063-8260-c3e592d9a16f"),
            ClientAccountId = Guid.Parse("b35ebf79-9e16-5bc7-9b4b-c7bd953411aa"),
            Status = "Booking Status",
            CreatedAtUtc = default,
            CancelledAtUtc = default,
            CreationTime = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc),
            CreatorId = null,
            LastModificationTime = null,
            LastModifierId = null,
            IsDeleted = false,
            DeletionTime = null,
            DeleterId = null,
            StatusSearch = NormalizeSearchValue("Booking Status"),
        };

        var webhookDelivery = new WebhookDelivery
        {
            Id = Guid.Parse("c5f37c3d-5534-56a8-b82d-0387a8c251d1"),
            BookingId = Guid.Parse("524989b8-733b-50a7-b023-41030f13572a"),
            EventType = "WebhookDelivery EventType",
            Status = "WebhookDelivery Status",
            PayloadJson = "WebhookDelivery PayloadJson",
            Attempts = 6,
            NextAttemptAtUtc = default,
            CreatedAtUtc = default,
            CreationTime = new DateTime(2026, 1, 6, 0, 0, 0, DateTimeKind.Utc),
            CreatorId = null,
            LastModificationTime = null,
            LastModifierId = null,
            IsDeleted = false,
            DeletionTime = null,
            DeleterId = null,
            EventTypeSearch = NormalizeSearchValue("WebhookDelivery EventType"),
            StatusSearch = NormalizeSearchValue("WebhookDelivery Status"),
            PayloadJsonSearch = NormalizeSearchValue("WebhookDelivery PayloadJson"),
        };

        if (!await db.Roles.AnyAsync(x => x.Code == "Admin", cancellationToken))
        {
            db.Roles.Add(roleAdmin);
        }

        if (!await db.Permissions.AnyAsync(x => x.Code == "BookingAccount.Read", cancellationToken))
        {
            db.Permissions.Add(permissionBookingAccountRead);
        }

        if (!await db.Permissions.AnyAsync(x => x.Code == "Business.Read", cancellationToken))
        {
            db.Permissions.Add(permissionBusinessRead);
        }

        if (!await db.Permissions.AnyAsync(x => x.Code == "ScheduleRule.Read", cancellationToken))
        {
            db.Permissions.Add(permissionScheduleRuleRead);
        }

        if (!await db.Permissions.AnyAsync(x => x.Code == "BookingSlot.Read", cancellationToken))
        {
            db.Permissions.Add(permissionBookingSlotRead);
        }

        if (!await db.Permissions.AnyAsync(x => x.Code == "Booking.Read", cancellationToken))
        {
            db.Permissions.Add(permissionBookingRead);
        }

        if (!await db.Permissions.AnyAsync(x => x.Code == "WebhookDelivery.Read", cancellationToken))
        {
            db.Permissions.Add(permissionWebhookDeliveryRead);
        }

        if (!await db.RolePermissions.AnyAsync(x => x.RoleId == rolePermissionAdminBookingAccountRead.RoleId && x.PermissionId == rolePermissionAdminBookingAccountRead.PermissionId, cancellationToken))
        {
            db.RolePermissions.Add(rolePermissionAdminBookingAccountRead);
        }

        if (!await db.RolePermissions.AnyAsync(x => x.RoleId == rolePermissionAdminBusinessRead.RoleId && x.PermissionId == rolePermissionAdminBusinessRead.PermissionId, cancellationToken))
        {
            db.RolePermissions.Add(rolePermissionAdminBusinessRead);
        }

        if (!await db.RolePermissions.AnyAsync(x => x.RoleId == rolePermissionAdminScheduleRuleRead.RoleId && x.PermissionId == rolePermissionAdminScheduleRuleRead.PermissionId, cancellationToken))
        {
            db.RolePermissions.Add(rolePermissionAdminScheduleRuleRead);
        }

        if (!await db.RolePermissions.AnyAsync(x => x.RoleId == rolePermissionAdminBookingSlotRead.RoleId && x.PermissionId == rolePermissionAdminBookingSlotRead.PermissionId, cancellationToken))
        {
            db.RolePermissions.Add(rolePermissionAdminBookingSlotRead);
        }

        if (!await db.RolePermissions.AnyAsync(x => x.RoleId == rolePermissionAdminBookingRead.RoleId && x.PermissionId == rolePermissionAdminBookingRead.PermissionId, cancellationToken))
        {
            db.RolePermissions.Add(rolePermissionAdminBookingRead);
        }

        if (!await db.RolePermissions.AnyAsync(x => x.RoleId == rolePermissionAdminWebhookDeliveryRead.RoleId && x.PermissionId == rolePermissionAdminWebhookDeliveryRead.PermissionId, cancellationToken))
        {
            db.RolePermissions.Add(rolePermissionAdminWebhookDeliveryRead);
        }

        if (!await db.BookingAccounts.AnyAsync(cancellationToken))
        {
            db.BookingAccounts.Add(bookingAccount);
            db.Businesses.Add(business);
            db.ScheduleRules.Add(scheduleRule);
            db.BookingSlots.Add(bookingSlot);
            db.Bookings.Add(booking);
            db.WebhookDeliveries.Add(webhookDelivery);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task UpsertSeedHistoryAsync(
        ServiceBookingDbContext db,
        AppForgeSeedHistory entry,
        CancellationToken cancellationToken)
    {
        var existing = await db.AppForgeSeedHistory.FirstOrDefaultAsync(
            x => x.ModelId == entry.ModelId
                && x.ModelVersion == entry.ModelVersion
                && x.SeedSetName == entry.SeedSetName
                && x.TableName == entry.TableName,
            cancellationToken);

        if (existing is null)
        {
            db.AppForgeSeedHistory.Add(entry);
            return;
        }

        existing.SourceMdHash = entry.SourceMdHash;
        existing.SeedHash = entry.SeedHash;
        existing.AppliedAt = entry.AppliedAt;
    }

    private static string NormalizeSearchValue(string? value)
    {
        return value?.Trim().ToUpperInvariant() ?? string.Empty;
    }
}
