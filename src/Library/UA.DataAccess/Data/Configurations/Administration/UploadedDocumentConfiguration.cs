using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class UploadedDocumentConfiguration : AuditableEntityConfiguration<UploadedDocument>
{
    protected override void ConfigureEntity(EntityTypeBuilder<UploadedDocument> builder)
    {
        builder.ToTable("UploadedDocument", "sec", table =>
        {
            table.HasCheckConstraint("CK_UploadedDocument_SizeBytes", "[SizeBytes] > 0");
        });
        builder.Property(e => e.ContentType).HasMaxLength(100);
        builder.Property(e => e.FileName).HasMaxLength(260);
        builder.Property(e => e.StorageKey).HasMaxLength(260);
        builder.Property(e => e.Sha256).HasMaxLength(64);

        builder.HasIndex(e => e.StorageKey).IsUnique();
        builder.HasIndex(e => new { e.DocumentCategoryId, e.ContentType });

        builder.HasOne(e => e.FileType).WithMany()
            .HasForeignKey(e => new { e.DocumentCategoryId, e.ContentType })
            .HasPrincipalKey(e => new { e.DocumentCategoryId, e.ContentType })
            .OnDelete(DeleteBehavior.NoAction);
    }
}
