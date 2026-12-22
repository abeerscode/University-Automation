using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class CoursePrerequisiteConfiguration : AuditableEntityConfiguration<CoursePrerequisite>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CoursePrerequisite> builder)
    {
        builder.ToTable("CoursePrerequisite", "aca", table =>
            table.HasCheckConstraint("CK_CoursePrerequisite_NotItself", "[CurriculumCourseId] <> [RequiredCurriculumCourseId]"));

        builder.HasIndex(e => new { e.CurriculumCourseId, e.RequiredCurriculumCourseId }).IsUnique();
        builder.HasIndex(e => e.RequiredCurriculumCourseId);

        builder.HasOne(e => e.CurriculumCourse).WithMany(c => c.Prerequisites).HasForeignKey(e => e.CurriculumCourseId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.RequiredCurriculumCourse).WithMany().HasForeignKey(e => e.RequiredCurriculumCourseId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
