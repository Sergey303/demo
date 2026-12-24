using Demo.ServiceBooking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Demo.ServiceBooking.Persistence.Configurations;

public sealed class ScheduleRuleConfiguration : IEntityTypeConfiguration<ScheduleRule>
{
    public void Configure(EntityTypeBuilder<ScheduleRule> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("ScheduleRules");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.BusinessId).IsRequired();
        builder.Property(x => x.Weekday).IsRequired();
        builder.Property(x => x.StartMinute).IsRequired();
        builder.Property(x => x.EndMinute).IsRequired();
        builder.Property(x => x.Capacity).IsRequired();
        builder.Property(x => x.Mode).IsRequired();
        builder.Property(x => x.Mode).HasMaxLength(16);
        builder.ToTable("ScheduleRules", table => table.HasCheckConstraint("CK_ScheduleRules_Mode_Standard", "LENGTH(\"Mode\") <= 16"));
        builder.Property(x => x.CreationTime).IsRequired();
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.HasQueryFilter(x => !x.IsDeleted);
        builder.HasIndex(x => x.IsDeleted)
            .HasDatabaseName("IX_ScheduleRules_IsDeleted");
        builder.Property(x => x.ModeSearch).IsRequired();
        builder.Property(x => x.ModeSearch).HasMaxLength(16);
        builder.HasOne(x => x.Business)
            .WithMany(x => x.ScheduleRules)
            .HasForeignKey(x => x.BusinessId)
            .IsRequired();
        builder.HasIndex(x => new { x.BusinessId, x.Weekday })
            .HasDatabaseName("IX_ScheduleRules_Business_Weekday");
        builder.HasIndex(x => x.ModeSearch)
            .HasDatabaseName("IX_ScheduleRules_ModeSearch");
    }
}
