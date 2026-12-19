using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class ImportErrorConfiguration : IEntityTypeConfiguration<ImportError>
{
    public void Configure(EntityTypeBuilder<ImportError> builder)
    {
        builder.HasKey(e => e.Id);
        builder.ToTable("ImportError", "sec", table =>
        {
            table.HasCheckConstraint("CK_ImportError_RowNo", "[RowNo] >= 1");
        });
        builder.Property(e => e.ColumnName).HasMaxLength(100);
        builder.Property(e => e.RejectedValue).HasMaxLength(500);
        builder.Property(e => e.Message).HasMaxLength(500);

        builder.HasIndex(e => new { e.ImportBatchId, e.RowNo });

        builder.HasOne(e => e.ImportBatch).WithMany(e => e.Errors).HasForeignKey(e => e.ImportBatchId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
