using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class CourseAttendanceConfiguration : AuditableEntityConfiguration<CourseAttendance>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CourseAttendance> builder)
    {
        builder.ToTable("CourseAttendance", "aca", table =>
        {
            table.HasCheckConstraint("CK_CourseAttendance_Classes",
                "[ClassesCounted] >= 0 AND [ClassesExcused] >= 0 AND [ClassesAttended] BETWEEN 0 AND [ClassesCounted]");
            table.HasCheckConstraint("CK_CourseAttendance_Percent",
                "([ClassesCounted] = 0 AND [AttendancePercent] IS NULL AND [Marks] IS NULL) OR ([ClassesCounted] > 0 AND [AttendancePercent] IS NOT NULL AND [Marks] IS NOT NULL AND [AttendancePercent] BETWEEN 0 AND 100 AND [Marks] >= 0)");
        });
        builder.Property(e => e.AttendancePercent).HasPrecision(5, 2);
        builder.Property(e => e.Marks).HasPrecision(5, 2);

        builder.HasIndex(e => e.RegistrationCourseId).IsUnique();
        builder.HasIndex(e => e.AttendanceStandingId);
        builder.HasIndex(e => e.AttendanceScaleId);

        builder.HasOne(e => e.AttendanceStanding).WithMany(p => p.Courses).HasForeignKey(e => e.AttendanceStandingId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.RegistrationCourse).WithOne().HasForeignKey<CourseAttendance>(e => e.RegistrationCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.AttendanceScale).WithMany().HasForeignKey(e => e.AttendanceScaleId).OnDelete(DeleteBehavior.NoAction);
    }
}
