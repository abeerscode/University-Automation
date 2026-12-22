using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class CurriculumCourseConfiguration : AuditableEntityConfiguration<CurriculumCourse>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CurriculumCourse> builder)
    {
        builder.ToTable("CurriculumCourse", "aca", table =>
        {
            table.HasCheckConstraint("CK_CurriculumCourse_YearNo", "[YearNo] BETWEEN 1 AND 4");
            table.HasCheckConstraint("CK_CurriculumCourse_SemesterNo", "[SemesterNo] IN (1, 2)");
            table.HasCheckConstraint("CK_CurriculumCourse_Credits", "[Credits] > 0");
            table.HasCheckConstraint("CK_CurriculumCourse_CourseType", Checks.In<CourseType>("CourseType"));
            table.HasCheckConstraint("CK_CurriculumCourse_Duration",
                "[DurationSemesters] = 1 OR ([DurationSemesters] = 2 AND [CourseType] = N'ProjectThesis' AND NOT ([YearNo] = 4 AND [SemesterNo] = 2))");
        });
        builder.Property(e => e.DurationSemesters).HasDefaultValue((byte)1);
        builder.Property(e => e.Title).HasMaxLength(200);
        builder.Property(e => e.Credits).HasPrecision(4, 1);

        builder.HasIndex(e => new { e.CurriculumVersionId, e.CourseId }).IsUnique();
        builder.HasIndex(e => new { e.CurriculumVersionId, e.YearNo, e.SemesterNo });
        builder.HasIndex(e => e.CourseId);
        builder.HasIndex(e => new { e.MarkSchemeId, e.CourseType });

        builder.HasOne(e => e.CurriculumVersion).WithMany(v => v.Courses).HasForeignKey(e => e.CurriculumVersionId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Course).WithMany().HasForeignKey(e => e.CourseId).OnDelete(DeleteBehavior.NoAction);
        // The composite key keeps the course type equal to the type of its mark scheme (BR-07).
        builder.HasOne(e => e.MarkScheme).WithMany().HasForeignKey(e => new { e.MarkSchemeId, e.CourseType })
            .HasPrincipalKey(m => new { m.Id, m.CourseType }).OnDelete(DeleteBehavior.NoAction);
    }
}
