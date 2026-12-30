using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class ExcusedAbsenceConfiguration : AuditableEntityConfiguration<ExcusedAbsence>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExcusedAbsence> builder)
    {
        builder.ToTable("ExcusedAbsence", "aca", table =>
        {
            table.HasCheckConstraint("CK_ExcusedAbsence_Status", Checks.In<ExcusedAbsenceStatus>("Status"));
            table.HasCheckConstraint("CK_ExcusedAbsence_Dates", "[ToDate] >= [FromDate]");
            table.HasCheckConstraint("CK_ExcusedAbsence_Decided",
                "([Status] IN (N'Approved', N'Refused', N'Revoked') AND [DecidedBy] IS NOT NULL AND [DecidedAt] IS NOT NULL) OR ([Status] IN (N'Requested', N'Withdrawn') AND [DecidedBy] IS NULL AND [DecidedAt] IS NULL)");
            table.HasCheckConstraint("CK_ExcusedAbsence_Approved",
                "([Status] IN (N'Approved', N'Revoked') AND [ApprovalRecordId] IS NOT NULL) OR ([Status] NOT IN (N'Approved', N'Revoked') AND [ApprovalRecordId] IS NULL)");
            table.HasCheckConstraint("CK_ExcusedAbsence_Revoked",
                "([Status] = N'Revoked' AND [RevokedBy] IS NOT NULL AND [RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL) OR ([Status] <> N'Revoked' AND [RevokedBy] IS NULL AND [RevokedAt] IS NULL AND [RevocationReason] IS NULL)");
            table.HasCheckConstraint("CK_ExcusedAbsence_Refused", "[Status] <> N'Refused' OR [DecisionReason] IS NOT NULL");
            table.HasCheckConstraint("CK_ExcusedAbsence_NotOwnApproval", "[DecidedBy] IS NULL OR [DecidedBy] <> [CreatedBy]");
        });
        builder.Property(e => e.EndorsedBy).HasMaxLength(200);
        builder.Property(e => e.DecisionReason).HasMaxLength(500);
        builder.Property(e => e.RevocationReason).HasMaxLength(500);

        builder.HasIndex(e => e.CorrectsId).IsUnique()
            .HasFilter("[CorrectsId] IS NOT NULL");
        builder.HasIndex(e => e.RevokedBy);
        builder.HasIndex(e => e.RegistrationId);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.CertificateDocumentId);
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.DecidedBy);

        builder.HasOne(e => e.Registration).WithMany(p => p.ExcusedAbsences).HasForeignKey(e => e.RegistrationId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.CertificateDocument).WithMany().HasForeignKey(e => e.CertificateDocumentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.DecidedByUser).WithMany().HasForeignKey(e => e.DecidedBy).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.RevokedByUser).WithMany().HasForeignKey(e => e.RevokedBy).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Corrects).WithMany().HasForeignKey(e => e.CorrectsId).OnDelete(DeleteBehavior.NoAction);
    }
}
