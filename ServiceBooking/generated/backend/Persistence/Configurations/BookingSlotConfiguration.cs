using Demo.ServiceBooking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Demo.ServiceBooking.Persistence.Configurations;

public sealed class BookingSlotConfiguration : IEntityTypeConfiguration<BookingSlot>
{
    public void Configure(EntityTypeBuilder<BookingSlot> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("BookingSlots");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.BusinessId).IsRequired();
        builder.Property(x => x.StartsAtUtc).IsRequired();
        builder.Property(x => x.Capacity).IsRequired();
        builder.Property(x => x.Mode).IsRequired();
        builder.Property(x => x.Mode).HasMaxLength(16);
        builder.Property(x => x.IsOpen).IsRequired();
        builder.ToTable("BookingSlots", table => table.HasCheckConstraint("CK_BookingSlots_Mode_Standard", "LENGTH(\"Mode\") <= 16"));
        builder.Property(x => x.CreationTime).IsRequired();
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.HasQueryFilter(x => !x.IsDeleted);
        builder.HasIndex(x => x.IsDeleted)
            .HasDatabaseName("IX_BookingSlots_IsDeleted");
        builder.Property(x => x.ModeSearch).IsRequired();
        builder.Property(x => x.ModeSearch).HasMaxLength(16);
        builder.HasOne(x => x.Business)
            .WithMany(x => x.Slots)
            .HasForeignKey(x => x.BusinessId)
            .IsRequired();
        builder.HasIndex(x => new { x.BusinessId, x.StartsAtUtc })
            .HasDatabaseName("UX_BookingSlots_Business_Start")
            .IsUnique();
        builder.HasIndex(x => x.ModeSearch)
            .HasDatabaseName("IX_BookingSlots_ModeSearch");
    }
}
