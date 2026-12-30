using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class GatewayPaymentDueConfiguration : AuditableEntityConfiguration<GatewayPaymentDue>
{
    protected override void ConfigureEntity(EntityTypeBuilder<GatewayPaymentDue> builder)
    {
        builder.ToTable("GatewayPaymentDue", "fin", table =>
        {
            table.HasCheckConstraint("CK_GatewayPaymentDue_Amount", "[Amount] > 0");
        });
        builder.Property(e => e.Amount).HasPrecision(18, 2);

        builder.HasIndex(e => new { e.GatewayPaymentId, e.DueId }).IsUnique();
        builder.HasIndex(e => new { e.GatewayPaymentId, e.LedgerAccountId });
        builder.HasIndex(e => new { e.DueId, e.LedgerAccountId });

        builder.HasOne(e => e.GatewayPayment).WithMany(p => p.Dues).HasForeignKey(e => new { e.GatewayPaymentId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Due).WithMany().HasForeignKey(e => new { e.DueId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
    }
}
