using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class TabulationCheckConfiguration : AuditableEntityConfiguration<TabulationCheck>
{
    protected override void ConfigureEntity(EntityTypeBuilder<TabulationCheck> builder)
    {
        builder.ToTable("TabulationCheck", "exm");

        builder.HasIndex(e => new { e.ResultSheetId, e.RoundNo, e.ExamDutyId }).IsUnique();
        builder.HasIndex(e => e.ExamDutyId);

        builder.HasOne(e => e.ResultSheet).WithMany(p => p.Checks).HasForeignKey(e => e.ResultSheetId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamDuty).WithMany().HasForeignKey(e => e.ExamDutyId).OnDelete(DeleteBehavior.NoAction);
    }
}
