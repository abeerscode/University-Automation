using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class GatewayPaymentConfiguration : AuditableEntityConfiguration<GatewayPayment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<GatewayPayment> builder)
    {
        builder.ToTable("GatewayPayment", "fin", table =>
        {
            table.HasCheckConstraint("CK_GatewayPayment_Gateway", Checks.In<PaymentGateway>("Gateway"));
            table.HasCheckConstraint("CK_GatewayPayment_Status", Checks.In<GatewayPaymentStatus>("Status"));
            table.HasCheckConstraint("CK_GatewayPayment_Amount", "[Amount] > 0 AND [ServiceCharge] >= 0");
            table.HasCheckConstraint("CK_GatewayPayment_Successful",
                "[Status] NOT IN (N'Successful', N'Mismatch') OR ([TransactionId] IS NOT NULL AND [ReceivedAmount] IS NOT NULL AND [CompletedAt] IS NOT NULL)");
            table.HasCheckConstraint("CK_GatewayPayment_Match",
                "([Status] <> N'Successful' OR [ReceivedAmount] = [Amount]) AND ([Status] <> N'Mismatch' OR [ReceivedAmount] <> [Amount])");
            table.HasCheckConstraint("CK_GatewayPayment_Resolved",
                "([ResolvedAt] IS NULL AND [ResolvedBy] IS NULL AND [Resolution] IS NULL) OR ([ResolvedAt] IS NOT NULL AND [ResolvedBy] IS NOT NULL AND [Resolution] IS NOT NULL)");
        });
        builder.Property(e => e.OrderNo).HasMaxLength(40);
        builder.Property(e => e.Amount).HasPrecision(18, 2);
        builder.Property(e => e.ServiceCharge).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(e => e.TransactionId).HasMaxLength(100);
        builder.Property(e => e.ReceivedAmount).HasPrecision(18, 2);
        builder.Property(e => e.FailureReason).HasMaxLength(500);
        builder.Property(e => e.Resolution).HasMaxLength(500);

        builder.HasAlternateKey(e => new { e.Id, e.LedgerAccountId }).HasName("UX_GatewayPayment_Id_LedgerAccountId");
        builder.HasIndex(e => e.OrderNo).IsUnique();
        builder.HasIndex(e => new { e.Gateway, e.TransactionId }).IsUnique()
            .HasFilter("[TransactionId] IS NOT NULL");
        builder.HasIndex(e => e.LedgerAccountId);
        builder.HasIndex(e => e.NextCheckAt).HasFilter("[NextCheckAt] IS NOT NULL");
        builder.HasIndex(e => new { e.Status, e.CreatedAt });
        builder.HasIndex(e => e.ResolvedBy);

        builder.HasOne(e => e.LedgerAccount).WithMany().HasForeignKey(e => e.LedgerAccountId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ResolvedByUser).WithMany().HasForeignKey(e => e.ResolvedBy).OnDelete(DeleteBehavior.NoAction);
    }
}
