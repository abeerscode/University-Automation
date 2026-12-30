using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class PaymentConfiguration : AuditableEntityConfiguration<Payment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payment", "fin", table =>
        {
            table.HasCheckConstraint("CK_Payment_Channel", Checks.In<PaymentChannel>("Channel"));
            table.HasCheckConstraint("CK_Payment_Source",
                "([Channel] = N'Online' AND [GatewayPaymentId] IS NOT NULL AND [BankSlipNumber] IS NULL) OR ([Channel] = N'BankBooth' AND [BankSlipNumber] IS NOT NULL AND [GatewayPaymentId] IS NULL)");
            table.HasCheckConstraint("CK_Payment_Amount", "[Amount] > 0");
            table.HasCheckConstraint("CK_Payment_Reversed", Checks.BothOrNeither("ReversedAt", "ReversalReason"));
            table.HasCheckConstraint("CK_Payment_OnlineStays", "[Channel] = N'BankBooth' OR [ReversedAt] IS NULL");
        });
        builder.Property(e => e.BankSlipNumber).HasMaxLength(50);
        builder.Property(e => e.Amount).HasPrecision(18, 2);
        builder.Property(e => e.ReversalReason).HasMaxLength(500);

        builder.HasAlternateKey(e => new { e.Id, e.LedgerAccountId }).HasName("UX_Payment_Id_LedgerAccountId");
        builder.HasIndex(e => e.GatewayPaymentId).IsUnique()
            .HasFilter("[GatewayPaymentId] IS NOT NULL");
        builder.HasIndex(e => e.BankSlipNumber).IsUnique()
            .HasFilter("[BankSlipNumber] IS NOT NULL AND [ReversedAt] IS NULL");
        builder.HasIndex(e => e.LedgerAccountId);
        builder.HasIndex(e => new { e.PaidOn, e.Channel });
        builder.HasIndex(e => new { e.GatewayPaymentId, e.LedgerAccountId });

        builder.HasOne(e => e.LedgerAccount).WithMany(p => p.Payments).HasForeignKey(e => e.LedgerAccountId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.GatewayPayment).WithMany().HasForeignKey(e => new { e.GatewayPaymentId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
    }
}
