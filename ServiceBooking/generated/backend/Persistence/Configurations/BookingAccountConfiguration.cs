using Demo.ServiceBooking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Demo.ServiceBooking.Persistence.Configurations;

public sealed class BookingAccountConfiguration : IEntityTypeConfiguration<BookingAccount>
{
    public void Configure(EntityTypeBuilder<BookingAccount> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("BookingAccounts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.FirstName).IsRequired();
        builder.Property(x => x.FirstName).HasMaxLength(80);
        builder.Property(x => x.LastName).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(80);
        builder.Property(x => x.Phone).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.ToTable("BookingAccounts", table => table.HasCheckConstraint("CK_BookingAccounts_FirstName_Standard", "LENGTH(\"FirstName\") <= 80"));
        builder.ToTable("BookingAccounts", table => table.HasCheckConstraint("CK_BookingAccounts_LastName_Standard", "LENGTH(\"LastName\") <= 80"));
        builder.ToTable("BookingAccounts", table => table.HasCheckConstraint("CK_BookingAccounts_Phone_Standard", "LENGTH(\"Phone\") <= 20"));
        builder.Property(x => x.CreationTime).IsRequired();
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.HasQueryFilter(x => !x.IsDeleted);
        builder.HasIndex(x => x.IsDeleted)
            .HasDatabaseName("IX_BookingAccounts_IsDeleted");
        builder.Property(x => x.FirstNameSearch).IsRequired();
        builder.Property(x => x.FirstNameSearch).HasMaxLength(80);
        builder.Property(x => x.LastNameSearch).IsRequired();
        builder.Property(x => x.LastNameSearch).HasMaxLength(80);
        builder.Property(x => x.PhoneSearch).IsRequired();
        builder.Property(x => x.PhoneSearch).HasMaxLength(20);
        builder.HasIndex(x => x.Phone)
            .HasDatabaseName("UX_BookingAccounts_Phone")
            .IsUnique();
        builder.HasIndex(x => x.FirstNameSearch)
            .HasDatabaseName("IX_BookingAccounts_FirstNameSearch");
        builder.HasIndex(x => x.LastNameSearch)
            .HasDatabaseName("IX_BookingAccounts_LastNameSearch");
        builder.HasIndex(x => x.PhoneSearch)
            .HasDatabaseName("IX_BookingAccounts_PhoneSearch");
    }
}
