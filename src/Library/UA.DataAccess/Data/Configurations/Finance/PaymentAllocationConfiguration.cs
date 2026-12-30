using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class PaymentAllocationConfiguration : AuditableEntityConfiguration<PaymentAllocation>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PaymentAllocation> builder)
    {
        builder.ToTable("PaymentAllocation", "fin", table =>
        {
            table.HasCheckConstraint("CK_PaymentAllocation_Amount", "[Amount] > 0");
            table.HasCheckConstraint("CK_PaymentAllocation_Released", Checks.BothOrNeither("ReleasedAt", "ReleaseReason"));
        });
        builder.Property(e => e.Amount).HasPrecision(18, 2);
        builder.Property(e => e.ReleaseReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.PaymentId, e.DueId }).IsUnique()
            .HasFilter("[ReleasedAt] IS NULL");
        builder.HasIndex(e => new { e.PaymentId, e.LedgerAccountId });
        builder.HasIndex(e => new { e.DueId, e.LedgerAccountId });

        builder.HasOne(e => e.Payment).WithMany(p => p.Allocations).HasForeignKey(e => new { e.PaymentId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Due).WithMany(p => p.Allocations).HasForeignKey(e => new { e.DueId, e.LedgerAccountId })
            .HasPrincipalKey(p => new { p.Id, p.LedgerAccountId }).OnDelete(DeleteBehavior.NoAction);
    }
}
