using Demo.ServiceBooking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Demo.ServiceBooking.Persistence.Configurations;

public sealed class BusinessConfiguration : IEntityTypeConfiguration<Business>
{
    public void Configure(EntityTypeBuilder<Business> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("Businesses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.OwnerAccountId).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(140);
        builder.Property(x => x.Slug).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(80);
        builder.Property(x => x.TimeZoneId).IsRequired();
        builder.Property(x => x.TimeZoneId).HasMaxLength(80);
        builder.ToTable("Businesses", table => table.HasCheckConstraint("CK_Businesses_Name_Standard", "\"Name\" IS NULL OR (LENGTH(\"Name\") <= 140)"));
        builder.ToTable("Businesses", table => table.HasCheckConstraint("CK_Businesses_Slug_Standard", "LENGTH(\"Slug\") <= 80"));
        builder.ToTable("Businesses", table => table.HasCheckConstraint("CK_Businesses_TimeZoneId_Standard", "LENGTH(\"TimeZoneId\") <= 80"));
        builder.Property(x => x.CreationTime).IsRequired();
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.HasQueryFilter(x => !x.IsDeleted);
        builder.HasIndex(x => x.IsDeleted)
            .HasDatabaseName("IX_Businesses_IsDeleted");
        builder.Property(x => x.NameSearch).IsRequired();
        builder.Property(x => x.NameSearch).HasMaxLength(140);
        builder.Property(x => x.SlugSearch).IsRequired();
        builder.Property(x => x.SlugSearch).HasMaxLength(80);
        builder.Property(x => x.TimeZoneIdSearch).IsRequired();
        builder.Property(x => x.TimeZoneIdSearch).HasMaxLength(80);
        builder.HasOne(x => x.OwnerAccount)
            .WithMany(x => x.Businesses)
            .HasForeignKey(x => x.OwnerAccountId)
            .IsRequired();
        builder.HasIndex(x => x.OwnerAccountId)
            .HasDatabaseName("UX_Businesses_OwnerAccount")
            .IsUnique();
        builder.HasIndex(x => x.Slug)
            .HasDatabaseName("UX_Businesses_Slug")
            .IsUnique();
        builder.HasIndex(x => x.NameSearch)
            .HasDatabaseName("IX_Businesses_NameSearch");
        builder.HasIndex(x => x.SlugSearch)
            .HasDatabaseName("IX_Businesses_SlugSearch");
        builder.HasIndex(x => x.TimeZoneIdSearch)
            .HasDatabaseName("IX_Businesses_TimeZoneIdSearch");
    }
}
