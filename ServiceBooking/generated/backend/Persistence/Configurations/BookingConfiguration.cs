using Demo.ServiceBooking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Demo.ServiceBooking.Persistence.Configurations;

public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("Bookings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.SlotId).IsRequired();
        builder.Property(x => x.ClientAccountId).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20);
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.ToTable("Bookings", table => table.HasCheckConstraint("CK_Bookings_Status_Standard", "LENGTH(\"Status\") <= 20"));
        builder.Property(x => x.CreationTime).IsRequired();
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.HasQueryFilter(x => !x.IsDeleted);
        builder.HasIndex(x => x.IsDeleted)
            .HasDatabaseName("IX_Bookings_IsDeleted");
        builder.Property(x => x.StatusSearch).IsRequired();
        builder.Property(x => x.StatusSearch).HasMaxLength(20);
        builder.HasOne(x => x.Slot)
            .WithMany(x => x.Bookings)
            .HasForeignKey(x => x.SlotId)
            .IsRequired();
        builder.HasOne(x => x.ClientAccount)
            .WithMany(x => x.Bookings)
            .HasForeignKey(x => x.ClientAccountId)
            .IsRequired();
        builder.HasIndex(x => new { x.SlotId, x.ClientAccountId })
            .HasDatabaseName("UX_Bookings_Slot_Client")
            .IsUnique();
        builder.HasIndex(x => x.ClientAccountId)
            .HasDatabaseName("IX_Bookings_Client");
        builder.HasIndex(x => x.StatusSearch)
            .HasDatabaseName("IX_Bookings_StatusSearch");
    }
}
