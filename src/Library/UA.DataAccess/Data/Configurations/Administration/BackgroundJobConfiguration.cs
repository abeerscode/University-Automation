using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class BackgroundJobConfiguration : AuditableEntityConfiguration<BackgroundJob>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BackgroundJob> builder)
    {
        builder.ToTable("BackgroundJob", "sec", table =>
        {
            table.HasCheckConstraint("CK_BackgroundJob_Status", Checks.In<JobStatus>("Status"));
            table.HasCheckConstraint("CK_BackgroundJob_ProgressPercent", "[ProgressPercent] BETWEEN 0 AND 100");
            table.HasCheckConstraint("CK_BackgroundJob_Failed", "[Status] <> N'Failed' OR [ErrorMessage] IS NOT NULL");
        });
        builder.Property(e => e.JobType).HasMaxLength(100);
        builder.Property(e => e.DeduplicationKey).HasMaxLength(200);
        builder.Property(e => e.ProgressPercent).HasPrecision(5, 2).HasDefaultValue(0m);
        builder.Property(e => e.AttemptCount).HasDefaultValue(0);
        builder.Property(e => e.ErrorMessage).HasMaxLength(2000);

        builder.HasIndex(e => e.DeduplicationKey)
            .IsUnique().HasFilter("[DeduplicationKey] IS NOT NULL AND [Status] IN (N'Queued', N'Running')");
        builder.HasIndex(e => new { e.Status, e.CreatedAt });
        builder.HasIndex(e => new { e.JobType, e.CreatedAt });
        builder.HasIndex(e => new { e.CreatedBy, e.CreatedAt });
        builder.HasIndex(e => e.ActingAppointmentId).HasFilter("[ActingAppointmentId] IS NOT NULL");
        builder.HasIndex(e => e.ImportBatchId);
        builder.HasIndex(e => e.ResultDocumentId);

        builder.HasOne(e => e.ActingAppointment).WithMany().HasForeignKey(e => e.ActingAppointmentId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ImportBatch).WithMany().HasForeignKey(e => e.ImportBatchId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ResultDocument).WithMany().HasForeignKey(e => e.ResultDocumentId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
