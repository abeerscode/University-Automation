using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class ReceiptConfiguration : AuditableEntityConfiguration<Receipt>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Receipt> builder)
    {
        builder.ToTable("Receipt", "fin", table =>
        {
            table.HasCheckConstraint("CK_Receipt_ReceiptNo", "[ReceiptNo] LIKE N'R-[0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9][0-9][0-9]'");
        });
        builder.Property(e => e.ReceiptNo).HasMaxLength(20);
        builder.Property(e => e.PayerName).HasMaxLength(200);
        builder.Property(e => e.PayerReference).HasMaxLength(30);

        builder.HasIndex(e => e.PaymentId).IsUnique();
        builder.HasIndex(e => e.ReceiptNo).IsUnique();

        builder.HasOne(e => e.Payment).WithOne().HasForeignKey<Receipt>(e => e.PaymentId).OnDelete(DeleteBehavior.NoAction);
    }
}
