using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class CourseOutcomeConfiguration : AuditableEntityConfiguration<CourseOutcome>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CourseOutcome> builder)
    {
        builder.ToTable("CourseOutcome", "aca", table =>
            table.HasCheckConstraint("CK_CourseOutcome_OutcomeNo", "[OutcomeNo] >= 1"));
        builder.Property(e => e.Description).HasMaxLength(1000);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => new { e.CurriculumCourseId, e.OutcomeNo }).IsUnique();

        builder.HasOne(e => e.CurriculumCourse).WithMany().HasForeignKey(e => e.CurriculumCourseId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
