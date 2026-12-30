using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class LedgerEntryConfiguration : AuditableEntityConfiguration<LedgerEntry>
{
    protected override void ConfigureEntity(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("LedgerEntry", "fin", table =>
        {
            table.HasCheckConstraint("CK_LedgerEntry_EntryType", Checks.In<LedgerEntryType>("EntryType"));
            table.HasCheckConstraint("CK_LedgerEntry_Sign",
                "([EntryType] IN (N'Due', N'PaymentReversal', N'WaiverReversal', N'Refund') AND [Amount] > 0) OR ([EntryType] IN (N'Payment', N'Waiver', N'DueCancellation', N'RefundReversal') AND [Amount] < 0)");
            table.HasCheckConstraint("CK_LedgerEntry_Source",
                "([EntryType] IN (N'Due', N'DueCancellation') AND [DueId] IS NOT NULL AND [PaymentId] IS NULL AND [WaiverId] IS NULL AND [RefundId] IS NULL) OR ([EntryType] IN (N'Payment', N'PaymentReversal') AND [PaymentId] IS NOT NULL AND [DueId] IS NULL AND [WaiverId] IS NULL AND [RefundId] IS NULL) OR ([EntryType] IN (N'Waiver', N'WaiverReversal') AND [WaiverId] IS NOT NULL AND [DueId] IS NULL AND [PaymentId] IS NULL AND [RefundId] IS NULL) OR ([EntryType] IN (N'Refund', N'RefundReversal') AND [RefundId] IS NOT NULL AND [DueId] IS NULL AND [PaymentId] IS NULL AND [WaiverId] IS NULL)");
            table.HasCheckConstraint("CK_LedgerEntry_Reverses",
                "([EntryType] IN (N'DueCancellation', N'PaymentReversal', N'WaiverReversal', N'Refund', N'RefundReversal') AND [ReversesId] IS NOT NULL AND [Reason] IS NOT NULL) OR ([EntryType] NOT IN (N'DueCancellation', N'PaymentReversal', N'WaiverReversal', N'Refund', N'RefundReversal') AND [ReversesId] IS NULL)");
            table.HasTrigger("TR_LedgerEntry_AppendOnly");
        });
        builder.Property(e => e.Amount).HasPrecision(18, 2);
        builder.Property(e => e.Reason).HasMaxLength(500);

        builder.HasAlternateKey(e => new { e.Id, e.LedgerAccountId }).HasName("UX_LedgerEntry_Id_LedgerAccountId");
        builder.HasIndex(e => e.ReversesId).IsUnique()
            .HasFilter("[ReversesId] IS NOT NULL AND [EntryType] <> N'Refund'");
        builder.HasIndex(e => new { e.DueId, e.EntryType }).IsUnique()
            .HasFilter("[DueId] IS NOT NULL");
        builder.HasIndex(e => new { e.PaymentId, e.EntryType }).IsUnique()
            .HasFilter("[PaymentId] IS NOT NULL");
        builder.HasIndex(e => new { e.WaiverId, e.EntryType }).IsUnique()
            .HasFilter("[WaiverId] IS NOT NULL");
        builder.HasIndex(e => new { e.RefundId, e.EntryType }).IsUnique()
            .HasFilter("[RefundId] IS NOT NULL");
        builder.HasIndex(e => new { e.LedgerAccountId, e.Id });
        builder.HasIndex(e => new { e.ReversesId, e.LedgerAccountId });
        builder.HasIndex(e => e.EntryDate);

        builder.HasOne(e => e.LedgerAccount).WithMany(p => p.Entries).HasForeignKey(e => e.LedgerAccountId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Due).WithMany().HasForeignKey(e => new { e.DueId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Payment).WithMany().HasForeignKey(e => new { e.PaymentId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Waiver).WithMany().HasForeignKey(e => new { e.WaiverId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Refund).WithMany().HasForeignKey(e => new { e.RefundId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Reverses).WithMany().HasForeignKey(e => new { e.ReversesId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
    }
}
