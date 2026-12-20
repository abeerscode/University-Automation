using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class ApprovalRecordConfiguration : AuditableEntityConfiguration<ApprovalRecord>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ApprovalRecord> builder)
    {
        builder.ToTable("ApprovalRecord", "sec", table =>
        {
            table.HasCheckConstraint("CK_ApprovalRecord_ReferenceNo",
                "[ReferenceNo] LIKE '%_-%_-[0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9]'");
            table.HasCheckConstraint("CK_ApprovalRecord_Correction",
                Checks.BothOrNeither("SupersedesId", "CorrectionReason"));
            table.HasCheckConstraint("CK_ApprovalRecord_Scope", Checks.In<ApprovalScope>("Scope"));
            table.HasCheckConstraint("CK_ApprovalRecord_ScopeDepartment",
                "[Scope] IS NULL OR ([Scope] = N'OwnDepartment' AND [DepartmentId] IS NOT NULL) OR ([Scope] <> N'OwnDepartment' AND [DepartmentId] IS NULL)");
        });
        builder.Property(e => e.ReferenceNo).HasMaxLength(40);
        builder.Property(e => e.ApproverName).HasMaxLength(200);
        builder.Property(e => e.Subject).HasMaxLength(500);
        builder.Property(e => e.CorrectionReason).HasMaxLength(500);

        builder.HasIndex(e => e.ReferenceNo, "UX_ApprovalRecord_ReferenceNo").IsUnique().HasFilter("[IsCurrent] = 1");
        builder.HasIndex(e => e.ReferenceNo, "IX_ApprovalRecord_ReferenceNo");
        builder.HasIndex(e => e.SupersedesId).IsUnique().HasFilter("[SupersedesId] IS NOT NULL");
        builder.HasIndex(e => new { e.ApprovalTypeId, e.DecisionDate });
        builder.HasIndex(e => e.ApprovingBodyId);
        builder.HasIndex(e => e.DepartmentId);
        builder.HasIndex(e => e.DecisionDate);
        builder.HasIndex(e => e.ScannedDocumentId);

        builder.HasOne(e => e.ApprovalType).WithMany().HasForeignKey(e => e.ApprovalTypeId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovingBody).WithMany().HasForeignKey(e => e.ApprovingBodyId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ScannedDocument).WithMany().HasForeignKey(e => e.ScannedDocumentId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Supersedes).WithMany().HasForeignKey(e => e.SupersedesId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
