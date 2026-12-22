using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class ProgramOutcomeConfiguration : AuditableEntityConfiguration<ProgramOutcome>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ProgramOutcome> builder)
    {
        builder.ToTable("ProgramOutcome", "aca", table =>
            table.HasCheckConstraint("CK_ProgramOutcome_OutcomeNo", "[OutcomeNo] >= 1"));
        builder.Property(e => e.Title).HasMaxLength(200);
        builder.Property(e => e.Description).HasMaxLength(1000);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => new { e.CurriculumVersionId, e.OutcomeNo }).IsUnique();

        builder.HasOne(e => e.CurriculumVersion).WithMany().HasForeignKey(e => e.CurriculumVersionId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
