using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class MakeUpTestConfiguration : AuditableEntityConfiguration<MakeUpTest>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MakeUpTest> builder)
    {
        builder.ToTable("MakeUpTest", "exm", table =>
        {
            table.HasCheckConstraint("CK_MakeUpTest_Cause", Checks.In<MakeUpCause>("Cause"));
            table.HasCheckConstraint("CK_MakeUpTest_Status", Checks.In<MakeUpTestStatus>("Status"));
            table.HasCheckConstraint("CK_MakeUpTest_Decided",
                "([Status] = N'Requested' AND [DecidedBy] IS NULL AND [DecidedAt] IS NULL) OR ([Status] <> N'Requested' AND [DecidedBy] IS NOT NULL AND [DecidedAt] IS NOT NULL)");
            table.HasCheckConstraint("CK_MakeUpTest_Approved", "[Status] <> N'Approved' OR [ApprovalRecordId] IS NOT NULL");
            table.HasCheckConstraint("CK_MakeUpTest_Refused", "[Status] <> N'Refused' OR [DecisionReason] IS NOT NULL");
            table.HasCheckConstraint("CK_MakeUpTest_NotOwnApproval", "[DecidedBy] <> [CreatedBy]");
        });
        builder.Property(e => e.StudentId).HasColumnType("char(8)");
        builder.Property(e => e.DecisionReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.OfferingId, e.StudentId }).IsUnique()
            .HasFilter("[Status] <> N'Refused'");
        builder.HasIndex(e => new { e.InCourseAssessmentId, e.OfferingId });
        builder.HasIndex(e => e.StudentId);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.EvidenceDocumentId);
        builder.HasIndex(e => e.DecidedBy);

        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.EvidenceDocument).WithMany().HasForeignKey(e => e.EvidenceDocumentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.DecidedByUser).WithMany().HasForeignKey(e => e.DecidedBy).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.InCourseAssessment).WithMany().HasForeignKey(e => new { e.InCourseAssessmentId, e.OfferingId })
            .HasPrincipalKey(p => new { p.Id, p.OfferingId }).OnDelete(DeleteBehavior.NoAction);
    }
}
