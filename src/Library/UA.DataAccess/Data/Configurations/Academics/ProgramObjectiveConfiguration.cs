using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class ProgramObjectiveConfiguration : AuditableEntityConfiguration<ProgramObjective>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ProgramObjective> builder)
    {
        builder.ToTable("ProgramObjective", "aca", table =>
            table.HasCheckConstraint("CK_ProgramObjective_ObjectiveNo", "[ObjectiveNo] >= 1"));
        builder.Property(e => e.Description).HasMaxLength(1000);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => new { e.CurriculumVersionId, e.ObjectiveNo }).IsUnique();

        builder.HasOne(e => e.CurriculumVersion).WithMany().HasForeignKey(e => e.CurriculumVersionId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
