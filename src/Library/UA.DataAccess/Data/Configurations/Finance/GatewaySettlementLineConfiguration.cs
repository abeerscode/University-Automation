using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class GatewaySettlementLineConfiguration : AuditableEntityConfiguration<GatewaySettlementLine>
{
    protected override void ConfigureEntity(EntityTypeBuilder<GatewaySettlementLine> builder)
    {
        builder.ToTable("GatewaySettlementLine", "fin", table =>
        {
            table.HasCheckConstraint("CK_GatewaySettlementLine_Gateway", Checks.In<PaymentGateway>("Gateway"));
            table.HasCheckConstraint("CK_GatewaySettlementLine_Amount", "[Amount] <> 0");
        });
        builder.Property(e => e.TransactionId).HasMaxLength(100);
        builder.Property(e => e.LineReference).HasMaxLength(100);
        builder.Property(e => e.Amount).HasPrecision(18, 2);

        builder.HasIndex(e => new { e.Gateway, e.TransactionId, e.LineReference }).IsUnique();
        builder.HasIndex(e => e.ImportBatchId);
        builder.HasIndex(e => e.SettledOn);

        builder.HasOne(e => e.ImportBatch).WithMany().HasForeignKey(e => e.ImportBatchId).OnDelete(DeleteBehavior.NoAction);
    }
}
