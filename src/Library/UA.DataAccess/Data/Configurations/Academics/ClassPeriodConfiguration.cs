using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class ClassPeriodConfiguration : AuditableEntityConfiguration<ClassPeriod>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ClassPeriod> builder)
    {
        builder.ToTable("ClassPeriod", "aca", table =>
        {
            table.HasCheckConstraint("CK_ClassPeriod_PeriodType", Checks.In<ClassPeriodType>("PeriodType"));
            table.HasCheckConstraint("CK_ClassPeriod_PeriodNo", "[PeriodNo] >= 1");
            table.HasCheckConstraint("CK_ClassPeriod_Length",
                "[EndTime] > [StartTime] AND DATEDIFF(minute, [StartTime], [EndTime]) = CASE [PeriodType] WHEN N'Theory' THEN 60 ELSE 90 END");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.StartTime).HasPrecision(0);
        builder.Property(e => e.EndTime).HasPrecision(0);

        builder.HasIndex(e => new { e.ClassPeriodSetId, e.PeriodType, e.PeriodNo }).IsUnique();

        builder.HasOne(e => e.ClassPeriodSet).WithMany(p => p.Periods).HasForeignKey(e => e.ClassPeriodSetId).OnDelete(DeleteBehavior.NoAction);

        builder.HasData(AcademicsSeed.ClassPeriods);
    }
}
