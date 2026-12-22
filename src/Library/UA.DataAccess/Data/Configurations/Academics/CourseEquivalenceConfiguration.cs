using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class CourseEquivalenceConfiguration : AuditableEntityConfiguration<CourseEquivalence>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CourseEquivalence> builder)
    {
        builder.ToTable("CourseEquivalence", "aca");

        builder.HasIndex(e => new { e.CurriculumEquivalenceId, e.OldCurriculumCourseId }).IsUnique();
        builder.HasIndex(e => e.OldCurriculumCourseId);
        builder.HasIndex(e => e.NewCurriculumCourseId);

        builder.HasOne(e => e.CurriculumEquivalence).WithMany(t => t.Lines).HasForeignKey(e => e.CurriculumEquivalenceId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.OldCurriculumCourse).WithMany().HasForeignKey(e => e.OldCurriculumCourseId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.NewCurriculumCourse).WithMany().HasForeignKey(e => e.NewCurriculumCourseId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
