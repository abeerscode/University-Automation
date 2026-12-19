using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class BackupRunConfiguration : AuditableEntityConfiguration<BackupRun>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BackupRun> builder)
    {
        builder.ToTable("BackupRun", "sec", table =>
        {
            table.HasCheckConstraint("CK_BackupRun_Kind", Checks.In<BackupKind>("Kind"));
            table.HasCheckConstraint("CK_BackupRun_Status", Checks.In<RunStatus>("Status"));
            table.HasCheckConstraint("CK_BackupRun_KeepAs",
                "([Kind] = N'Full' AND [KeepAs] IS NOT NULL AND [KeepAs] IN (N'Daily', N'Monthly')) OR ([Kind] = N'Log' AND [KeepAs] IS NULL)");
            table.HasCheckConstraint("CK_BackupRun_Failed", "[Status] <> N'Failed' OR [ErrorMessage] IS NOT NULL");
        });
        builder.Property(e => e.FileName).HasMaxLength(260);
        builder.Property(e => e.ErrorMessage).HasMaxLength(2000);

        builder.HasIndex(e => e.FileName).IsUnique();
        builder.HasIndex(e => new { e.Kind, e.StartedAt });
        builder.HasIndex(e => new { e.Status, e.StartedAt });
    }
}
