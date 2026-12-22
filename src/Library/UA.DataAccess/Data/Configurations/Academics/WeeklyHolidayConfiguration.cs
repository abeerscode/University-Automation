using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class WeeklyHolidayConfiguration : AuditableEntityConfiguration<WeeklyHoliday>
{
    protected override void ConfigureEntity(EntityTypeBuilder<WeeklyHoliday> builder)
    {
        builder.ToTable("WeeklyHoliday", "aca", table =>
        {
            table.HasCheckConstraint("CK_WeeklyHoliday_DayOfWeek", Checks.In<DayOfWeek>("DayOfWeek"));
            table.HasCheckConstraint("CK_WeeklyHoliday_EffectiveTo", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();

        builder.HasIndex(e => new { e.DayOfWeek, e.EffectiveFrom }).IsUnique();
        builder.HasIndex(e => e.DayOfWeek, "UX_WeeklyHoliday_Current").IsUnique().HasFilter("[EffectiveTo] IS NULL");

        builder.HasData(AcademicsSeed.WeeklyHolidays);
    }
}
