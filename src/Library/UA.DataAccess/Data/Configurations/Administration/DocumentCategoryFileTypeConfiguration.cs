using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class DocumentCategoryFileTypeConfiguration : AuditableEntityConfiguration<DocumentCategoryFileType>
{
    protected override void ConfigureEntity(EntityTypeBuilder<DocumentCategoryFileType> builder)
    {
        builder.ToTable("DocumentCategoryFileType", "sec");
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.ContentType).HasMaxLength(100);

        builder.HasAlternateKey(e => new { e.DocumentCategoryId, e.ContentType })
            .HasName("UX_DocumentCategoryFileType_DocumentCategoryId_ContentType");

        builder.HasOne(e => e.DocumentCategory).WithMany(e => e.FileTypes).HasForeignKey(e => e.DocumentCategoryId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasData(AdministrationSeed.DocumentCategoryFileTypes);
    }
}
