using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class CurriculumVersionConfiguration : AuditableEntityConfiguration<CurriculumVersion>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CurriculumVersion> builder)
    {
        builder.ToTable("CurriculumVersion", "aca", table =>
        {
            table.HasCheckConstraint("CK_CurriculumVersion_Status", Checks.In<CurriculumStatus>("Status"));
            table.HasCheckConstraint("CK_CurriculumVersion_VersionNo", "[VersionNo] >= 1");
            table.HasCheckConstraint("CK_CurriculumVersion_EffectiveFromYear", "[EffectiveFromYear] BETWEEN 2000 AND 2100");
            table.HasCheckConstraint("CK_CurriculumVersion_Approved", "[Status] <> N'Approved' OR [ApprovalRecordId] IS NOT NULL");
            table.HasCheckConstraint("CK_CurriculumVersion_Withdrawn",
                "([Status] = N'Withdrawn' AND [WithdrawalReason] IS NOT NULL) OR ([Status] <> N'Withdrawn' AND [WithdrawalReason] IS NULL)");
            table.HasCheckConstraint("CK_CurriculumVersion_Supersedes", "[SupersedesId] <> [Id]");
        });
        builder.Property(e => e.WithdrawalReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.ProgramId, e.VersionNo }).IsUnique();
        // aca.Batch refers to (Id, ProgramId), so that a batch follows a curriculum of its own program.
        builder.HasAlternateKey(e => new { e.Id, e.ProgramId }).HasName("UX_CurriculumVersion_Id_ProgramId");
        builder.HasIndex(e => new { e.ProgramId, e.EffectiveFromYear }, "UX_CurriculumVersion_ProgramId_EffectiveFromYear")
            .IsUnique().HasFilter("[Status] = N'Approved'");
        builder.HasIndex(e => e.SupersedesId, "UX_CurriculumVersion_SupersedesId")
            .IsUnique().HasFilter("[SupersedesId] IS NOT NULL AND [Status] = N'Approved'");
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.SupersedesId, "IX_CurriculumVersion_SupersedesId");
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.ImportBatchId);

        builder.HasOne(e => e.Program).WithMany().HasForeignKey(e => e.ProgramId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Supersedes).WithMany().HasForeignKey(e => e.SupersedesId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ImportBatch).WithMany().HasForeignKey(e => e.ImportBatchId).OnDelete(DeleteBehavior.NoAction);
    }
}
