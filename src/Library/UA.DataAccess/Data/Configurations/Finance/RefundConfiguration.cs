using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class RefundConfiguration : AuditableEntityConfiguration<Refund>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Refund> builder)
    {
        builder.ToTable("Refund", "fin", table =>
        {
            table.HasCheckConstraint("CK_Refund_Method", Checks.In<RefundMethod>("Method"));
            table.HasCheckConstraint("CK_Refund_Status", Checks.In<RefundStatus>("Status"));
            table.HasCheckConstraint("CK_Refund_Amount", "[Amount] > 0");
            table.HasCheckConstraint("CK_Refund_Refunded",
                "([Status] = N'Refunded' AND [TransferReference] IS NOT NULL AND [RefundedOn] IS NOT NULL) OR ([Status] <> N'Refunded' AND [TransferReference] IS NULL AND [RefundedOn] IS NULL)");
            table.HasCheckConstraint("CK_Refund_Cancelled",
                "([Status] = N'Cancelled' AND [CancellationReason] IS NOT NULL) OR ([Status] <> N'Cancelled' AND [CancellationReason] IS NULL)");
        });
        builder.Property(e => e.Amount).HasPrecision(18, 2);
        builder.Property(e => e.Reason).HasMaxLength(500);
        builder.Property(e => e.AccountReference).HasMaxLength(100);
        builder.Property(e => e.TransferReference).HasMaxLength(100);
        builder.Property(e => e.CancellationReason).HasMaxLength(500);

        builder.HasAlternateKey(e => new { e.Id, e.LedgerAccountId }).HasName("UX_Refund_Id_LedgerAccountId");
        builder.HasIndex(e => new { e.PaymentId, e.LedgerAccountId });
        builder.HasIndex(e => e.LedgerAccountId);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.ApprovalRecordId);

        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Payment).WithMany(p => p.Refunds).HasForeignKey(e => new { e.PaymentId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
    }
}
