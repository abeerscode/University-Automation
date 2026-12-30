using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ResultSheetConfiguration : AuditableEntityConfiguration<ResultSheet>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ResultSheet> builder)
    {
        builder.ToTable("ResultSheet", "exm", table =>
        {
            table.HasCheckConstraint("CK_ResultSheet_Status", Checks.In<ResultSheetStatus>("Status"));
            table.HasCheckConstraint("CK_ResultSheet_RoundNo", "[RoundNo] >= 1");
            table.HasCheckConstraint("CK_ResultSheet_Submitted",
                "([Status] IN (N'Submitted', N'Published') AND [SubmittedBy] IS NOT NULL AND [SubmittedAt] IS NOT NULL) OR ([Status] NOT IN (N'Submitted', N'Published') AND [SubmittedBy] IS NULL AND [SubmittedAt] IS NULL)");
            table.HasCheckConstraint("CK_ResultSheet_Published",
                "([Status] = N'Published' AND [PublishedBy] IS NOT NULL AND [PublishedAt] IS NOT NULL) OR ([Status] <> N'Published' AND [PublishedBy] IS NULL AND [PublishedAt] IS NULL)");
            table.HasCheckConstraint("CK_ResultSheet_NotOwnApproval", "[PublishedBy] <> [SubmittedBy]");
        });
        builder.Property(e => e.RoundNo).HasDefaultValue(1);
        builder.Property(e => e.ReturnReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.ExamEventId, e.ExamCommitteeId }).IsUnique();
        builder.HasIndex(e => e.ExamCommitteeId);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.SubmittedBy);
        builder.HasIndex(e => e.PublishedBy);

        builder.HasOne(e => e.ExamEvent).WithMany().HasForeignKey(e => e.ExamEventId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamCommittee).WithMany().HasForeignKey(e => e.ExamCommitteeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.SubmittedByUser).WithMany().HasForeignKey(e => e.SubmittedBy).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.PublishedByUser).WithMany().HasForeignKey(e => e.PublishedBy).OnDelete(DeleteBehavior.NoAction);
    }
}
