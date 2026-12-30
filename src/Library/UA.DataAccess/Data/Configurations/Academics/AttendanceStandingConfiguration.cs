using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class AttendanceStandingConfiguration : AuditableEntityConfiguration<AttendanceStanding>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AttendanceStanding> builder)
    {
        builder.ToTable("AttendanceStanding", "aca", table =>
        {
            table.HasCheckConstraint("CK_AttendanceStanding_AveragePercent",
                "[AveragePercent] IS NULL OR [AveragePercent] BETWEEN 0 AND 100");
            table.HasCheckConstraint("CK_AttendanceStanding_Thresholds",
                "[CollegiateThreshold] >= 75 AND [CollegiateThreshold] <= 100 AND [DisCollegiateThreshold] >= 0 AND [DisCollegiateThreshold] < [CollegiateThreshold]");
            table.HasCheckConstraint("CK_AttendanceStanding_Standing",
                "([Standing] = N'NotApplicable' AND [AveragePercent] IS NULL) OR ([AveragePercent] IS NOT NULL AND (([Standing] = N'Collegiate' AND [AveragePercent] >= [CollegiateThreshold]) OR ([Standing] = N'NonCollegiate' AND [AveragePercent] >= [DisCollegiateThreshold] AND [AveragePercent] < [CollegiateThreshold]) OR ([Standing] = N'DisCollegiate' AND [AveragePercent] < [DisCollegiateThreshold])))");
            table.HasCheckConstraint("CK_AttendanceStanding_Fine", "[FineDueId] IS NULL OR [Standing] = N'NonCollegiate'");
        });
        builder.Property(e => e.AveragePercent).HasPrecision(5, 2);
        builder.Property(e => e.CollegiateThreshold).HasPrecision(5, 2);
        builder.Property(e => e.DisCollegiateThreshold).HasPrecision(5, 2);

        builder.HasIndex(e => e.RegistrationId).IsUnique();
        builder.HasIndex(e => e.Standing);

        builder.HasOne(e => e.Registration).WithOne().HasForeignKey<AttendanceStanding>(e => e.RegistrationId).OnDelete(DeleteBehavior.NoAction);

        // FIN1
        builder.HasIndex(e => e.FineDueId).IsUnique().HasFilter("[FineDueId] IS NOT NULL");
        builder.HasOne(e => e.FineDue).WithOne().HasForeignKey<AttendanceStanding>(e => e.FineDueId).OnDelete(DeleteBehavior.NoAction);
    }
}
