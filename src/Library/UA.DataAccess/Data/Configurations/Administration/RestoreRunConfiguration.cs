using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class RestoreRunConfiguration : AuditableEntityConfiguration<RestoreRun>
{
    protected override void ConfigureEntity(EntityTypeBuilder<RestoreRun> builder)
    {
        builder.ToTable("RestoreRun", "sec", table =>
        {
            table.HasCheckConstraint("CK_RestoreRun_Purpose", Checks.In<RestorePurpose>("Purpose"));
            table.HasCheckConstraint("CK_RestoreRun_Status", Checks.In<RunStatus>("Status"));
            table.HasCheckConstraint("CK_RestoreRun_RestoredTo",
                "[Status] <> N'Succeeded' OR [RestoredTo] IS NOT NULL");
        });
        builder.Property(e => e.Notes).HasMaxLength(1000);

        builder.HasIndex(e => e.BackupRunId);
        builder.HasIndex(e => new { e.Purpose, e.StartedAt });

        builder.HasOne(e => e.BackupRun).WithMany().HasForeignKey(e => e.BackupRunId).OnDelete(DeleteBehavior.NoAction);
    }
}
