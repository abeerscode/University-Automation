using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class GatewayCallbackConfiguration : IEntityTypeConfiguration<GatewayCallback>
{
    public void Configure(EntityTypeBuilder<GatewayCallback> builder)
    {
        builder.HasKey(e => e.Id);
        builder.ToTable("GatewayCallback", "fin", table =>
        {
            table.HasCheckConstraint("CK_GatewayCallback_Gateway", Checks.In<PaymentGateway>("Gateway"));
            table.HasCheckConstraint("CK_GatewayCallback_Outcome", Checks.In<GatewayCallbackOutcome>("Outcome"));
            table.HasCheckConstraint("CK_GatewayCallback_Verified", "[IsVerified] = 1 OR [Outcome] = N'Rejected'");
            table.HasTrigger("TR_GatewayCallback_AppendOnly");
        });
        builder.Property(e => e.SourceAddress).HasMaxLength(45);
        builder.Property(e => e.OrderNo).HasMaxLength(40);
        builder.Property(e => e.TransactionId).HasMaxLength(100);
        builder.Property(e => e.Amount).HasPrecision(18, 2);
        builder.Property(e => e.Payload).HasMaxLength(4000);

        builder.HasIndex(e => e.ReceivedAt);
        builder.HasIndex(e => new { e.Outcome, e.ReceivedAt });
        builder.HasIndex(e => e.GatewayPaymentId);

        builder.HasOne(e => e.GatewayPayment).WithMany().HasForeignKey(e => e.GatewayPaymentId).OnDelete(DeleteBehavior.NoAction);
    }
}
