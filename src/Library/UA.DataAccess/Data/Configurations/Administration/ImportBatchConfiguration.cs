using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class ImportBatchConfiguration : AuditableEntityConfiguration<ImportBatch>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.ToTable("ImportBatch", "sec", table =>
        {
            table.HasCheckConstraint("CK_ImportBatch_ImportType", Checks.In<ImportType>("ImportType"));
            table.HasCheckConstraint("CK_ImportBatch_Status", Checks.In<ImportStatus>("Status"));
            table.HasCheckConstraint("CK_ImportBatch_TotalRows", "[TotalRows] >= 0");
            table.HasCheckConstraint("CK_ImportBatch_Imported", "[Status] <> N'Imported' OR [ImportedAt] IS NOT NULL");
        });

        builder.HasIndex(e => new { e.ImportType, e.CreatedAt });
        builder.HasIndex(e => new { e.Status, e.CreatedAt });
        builder.HasIndex(e => e.SourceDocumentId);

        builder.HasOne(e => e.SourceDocument).WithMany().HasForeignKey(e => e.SourceDocumentId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
