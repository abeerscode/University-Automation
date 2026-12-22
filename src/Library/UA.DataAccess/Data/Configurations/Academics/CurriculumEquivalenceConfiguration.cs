using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class CurriculumEquivalenceConfiguration : AuditableEntityConfiguration<CurriculumEquivalence>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CurriculumEquivalence> builder)
    {
        builder.ToTable("CurriculumEquivalence", "aca", table =>
        {
            table.HasCheckConstraint("CK_CurriculumEquivalence_Status", Checks.In<EquivalenceStatus>("Status"));
            table.HasCheckConstraint("CK_CurriculumEquivalence_VersionNo", "[VersionNo] >= 1");
            table.HasCheckConstraint("CK_CurriculumEquivalence_Pair", "[OldCurriculumVersionId] <> [NewCurriculumVersionId]");
            table.HasCheckConstraint("CK_CurriculumEquivalence_Approved",
                "([Status] IN (N'Approved', N'Superseded') AND [ApprovalRecordId] IS NOT NULL AND [ApprovedBy] IS NOT NULL AND [ApprovedAt] IS NOT NULL)"
                + " OR ([Status] NOT IN (N'Approved', N'Superseded') AND [ApprovalRecordId] IS NULL AND [ApprovedBy] IS NULL AND [ApprovedAt] IS NULL)");
            table.HasCheckConstraint("CK_CurriculumEquivalence_NotOwnApproval", "[ApprovedBy] <> [CreatedBy]");
        });

        builder.HasIndex(e => new { e.OldCurriculumVersionId, e.NewCurriculumVersionId, e.VersionNo }, "UX_CurriculumEquivalence_Version")
            .IsUnique();
        builder.HasIndex(e => new { e.OldCurriculumVersionId, e.NewCurriculumVersionId }, "UX_CurriculumEquivalence_Current")
            .IsUnique().HasFilter("[Status] = N'Approved'");
        builder.HasIndex(e => e.SupersedesId, "UX_CurriculumEquivalence_SupersedesId")
            .IsUnique().HasFilter("[SupersedesId] IS NOT NULL AND [Status] <> N'Withdrawn'");
        builder.HasIndex(e => e.SupersedesId, "IX_CurriculumEquivalence_SupersedesId");
        builder.HasIndex(e => e.NewCurriculumVersionId);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.ApprovedBy);

        builder.HasOne(e => e.OldCurriculumVersion).WithMany().HasForeignKey(e => e.OldCurriculumVersionId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.NewCurriculumVersion).WithMany().HasForeignKey(e => e.NewCurriculumVersionId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Supersedes).WithMany().HasForeignKey(e => e.SupersedesId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(e => e.ApprovedBy).OnDelete(DeleteBehavior.NoAction);
    }
}
