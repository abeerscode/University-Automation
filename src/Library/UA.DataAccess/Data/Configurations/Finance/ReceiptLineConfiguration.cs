using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class ReceiptLineConfiguration : AuditableEntityConfiguration<ReceiptLine>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ReceiptLine> builder)
    {
        builder.ToTable("ReceiptLine", "fin", table =>
        {
            table.HasCheckConstraint("CK_ReceiptLine_Amount", "[Amount] > 0");
            table.HasCheckConstraint("CK_ReceiptLine_LineNo", "[LineNo] >= 1");
        });
        builder.Property(e => e.Description).HasMaxLength(200);
        builder.Property(e => e.Amount).HasPrecision(18, 2);

        builder.HasIndex(e => new { e.ReceiptId, e.LineNo }).IsUnique();

        builder.HasOne(e => e.Receipt).WithMany(p => p.Lines).HasForeignKey(e => e.ReceiptId).OnDelete(DeleteBehavior.NoAction);
    }
}
