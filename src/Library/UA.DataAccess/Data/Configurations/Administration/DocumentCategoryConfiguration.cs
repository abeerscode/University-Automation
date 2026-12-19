using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class DocumentCategoryConfiguration : AuditableEntityConfiguration<DocumentCategory>
{
    protected override void ConfigureEntity(EntityTypeBuilder<DocumentCategory> builder)
    {
        builder.ToTable("DocumentCategory", "sec", table =>
        {
            table.HasCheckConstraint("CK_DocumentCategory_MaxSizeKb", "[MaxSizeKb] > 0");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Code).HasMaxLength(50);
        builder.Property(e => e.Name).HasMaxLength(100);

        builder.HasIndex(e => e.Code).IsUnique();

        builder.HasData(AdministrationSeed.DocumentCategories);
    }
}
