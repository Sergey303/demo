#nullable enable

using Demo.ServiceBooking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Demo.ServiceBooking.Persistence.Configurations;

public sealed class AppUserRoleConfiguration : IEntityTypeConfiguration<AppUserRole>
{
    public void Configure(EntityTypeBuilder<AppUserRole> builder)
    {
        builder.ToTable("AppUserRoles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AppUserId).IsRequired();
        builder.Property(x => x.RoleId).IsRequired();
        builder.HasIndex(x => new { x.AppUserId, x.RoleId }).IsUnique();
    }
}
