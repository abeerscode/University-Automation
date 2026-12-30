using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class WaiverConfiguration : AuditableEntityConfiguration<Waiver>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Waiver> builder)
    {
        builder.ToTable("Waiver", "fin", table =>
        {
            table.HasCheckConstraint("CK_Waiver_Share", Checks.In<WaiverShare>("Share"));
            table.HasCheckConstraint("CK_Waiver_Applied", Checks.BothOrNeither("DueId", "Amount"));
            table.HasCheckConstraint("CK_Waiver_Amount", "[Amount] IS NULL OR [Amount] > 0");
            table.HasCheckConstraint("CK_Waiver_Revoked",
                "([RevokedAt] IS NULL AND [RevocationReason] IS NULL AND [RevocationApprovalRecordId] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL)");
        });
        builder.Property(e => e.Amount).HasPrecision(18, 2);
        builder.Property(e => e.RevocationReason).HasMaxLength(500);

        builder.HasAlternateKey(e => new { e.Id, e.LedgerAccountId }).HasName("UX_Waiver_Id_LedgerAccountId");
        builder.HasIndex(e => new { e.LedgerAccountId, e.AcademicTermId }).IsUnique()
            .HasFilter("[RevokedAt] IS NULL");
        builder.HasIndex(e => e.DueId).IsUnique()
            .HasFilter("[DueId] IS NOT NULL AND [RevokedAt] IS NULL");
        builder.HasIndex(e => new { e.DueId, e.LedgerAccountId });
        builder.HasIndex(e => e.AcademicTermId);
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.RevocationApprovalRecordId);

        builder.HasOne(e => e.LedgerAccount).WithMany().HasForeignKey(e => e.LedgerAccountId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.AcademicTerm).WithMany().HasForeignKey(e => e.AcademicTermId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.RevocationApprovalRecord).WithMany().HasForeignKey(e => e.RevocationApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Due).WithMany(p => p.Waivers).HasForeignKey(e => new { e.DueId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
    }
}
