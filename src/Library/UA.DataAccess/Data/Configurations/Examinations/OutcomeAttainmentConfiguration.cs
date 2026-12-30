using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class OutcomeAttainmentConfiguration : AuditableEntityConfiguration<OutcomeAttainment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<OutcomeAttainment> builder)
    {
        builder.ToTable("OutcomeAttainment", "exm", table =>
        {
            table.HasCheckConstraint("CK_OutcomeAttainment_Students", "[StudentsReached] BETWEEN 0 AND [StudentsCounted]");
            table.HasCheckConstraint("CK_OutcomeAttainment_Target", "[TargetPercent] BETWEEN 0 AND 100");
        });
        builder.Property(e => e.TargetPercent).HasPrecision(5, 2);

        builder.HasIndex(e => new { e.OfferingId, e.CourseOutcomeId }).IsUnique();
        builder.HasIndex(e => e.CourseOutcomeId);

        builder.HasOne(e => e.Offering).WithMany().HasForeignKey(e => e.OfferingId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.CourseOutcome).WithMany().HasForeignKey(e => e.CourseOutcomeId).OnDelete(DeleteBehavior.NoAction);
    }
}
