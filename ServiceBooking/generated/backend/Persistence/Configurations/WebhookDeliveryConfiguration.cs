using Demo.ServiceBooking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Demo.ServiceBooking.Persistence.Configurations;

public sealed class WebhookDeliveryConfiguration : IEntityTypeConfiguration<WebhookDelivery>
{
    public void Configure(EntityTypeBuilder<WebhookDelivery> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("WebhookDeliveries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.BookingId).IsRequired();
        builder.Property(x => x.EventType).IsRequired();
        builder.Property(x => x.EventType).HasMaxLength(50);
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20);
        builder.Property(x => x.PayloadJson).IsRequired();
        builder.Property(x => x.PayloadJson).HasMaxLength(4000);
        builder.Property(x => x.Attempts).IsRequired();
        builder.Property(x => x.NextAttemptAtUtc).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.ToTable("WebhookDeliveries", table => table.HasCheckConstraint("CK_WebhookDeliveries_EventType_Standard", "LENGTH(\"EventType\") <= 50"));
        builder.ToTable("WebhookDeliveries", table => table.HasCheckConstraint("CK_WebhookDeliveries_Status_Standard", "LENGTH(\"Status\") <= 20"));
        builder.ToTable("WebhookDeliveries", table => table.HasCheckConstraint("CK_WebhookDeliveries_PayloadJson_Standard", "LENGTH(\"PayloadJson\") <= 4000"));
        builder.Property(x => x.CreationTime).IsRequired();
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.HasQueryFilter(x => !x.IsDeleted);
        builder.HasIndex(x => x.IsDeleted)
            .HasDatabaseName("IX_WebhookDeliveries_IsDeleted");
        builder.Property(x => x.EventTypeSearch).IsRequired();
        builder.Property(x => x.EventTypeSearch).HasMaxLength(50);
        builder.Property(x => x.StatusSearch).IsRequired();
        builder.Property(x => x.StatusSearch).HasMaxLength(20);
        builder.Property(x => x.PayloadJsonSearch).IsRequired();
        builder.Property(x => x.PayloadJsonSearch).HasMaxLength(4000);
        builder.HasOne(x => x.Booking)
            .WithMany(x => x.WebhookDeliveries)
            .HasForeignKey(x => x.BookingId)
            .IsRequired();
        builder.HasIndex(x => new { x.Status, x.NextAttemptAtUtc })
            .HasDatabaseName("IX_WebhookDeliveries_Status_NextAttempt");
        builder.HasIndex(x => x.EventTypeSearch)
            .HasDatabaseName("IX_WebhookDeliveries_EventTypeSearch");
        builder.HasIndex(x => x.StatusSearch)
            .HasDatabaseName("IX_WebhookDeliveries_StatusSearch");
        builder.HasIndex(x => x.PayloadJsonSearch)
            .HasDatabaseName("IX_WebhookDeliveries_PayloadJsonSearch");
    }
}
