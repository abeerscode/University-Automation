using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class CourseOutcomeMapConfiguration : AuditableEntityConfiguration<CourseOutcomeMap>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CourseOutcomeMap> builder)
    {
        builder.ToTable("CourseOutcomeMap", "aca", table =>
            table.HasCheckConstraint("CK_CourseOutcomeMap_Strength", "[Strength] BETWEEN 1 AND 3"));
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => new { e.CourseOutcomeId, e.ProgramOutcomeId }).IsUnique();
        builder.HasIndex(e => e.ProgramOutcomeId);

        builder.HasOne(e => e.CourseOutcome).WithMany().HasForeignKey(e => e.CourseOutcomeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ProgramOutcome).WithMany().HasForeignKey(e => e.ProgramOutcomeId).OnDelete(DeleteBehavior.NoAction);
    }
}
