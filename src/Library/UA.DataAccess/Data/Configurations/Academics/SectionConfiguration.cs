using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class SectionConfiguration : AuditableEntityConfiguration<Section>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Section> builder)
    {
        builder.ToTable("Section", "aca", table =>
        {
            table.HasCheckConstraint("CK_Section_Capacity", "[Capacity] >= 1");
            table.HasCheckConstraint("CK_Section_Roll", "[RollFrom] >= 1 AND [RollTo] >= [RollFrom] AND [RollTo] <= 999");
        });
        builder.Property(e => e.Name).HasMaxLength(10);

        builder.HasIndex(e => new { e.BatchId, e.Name }).IsUnique();
        builder.HasIndex(e => new { e.BatchId, e.RollFrom }).IsUnique();
        builder.HasIndex(e => e.ImportBatchId);

        builder.HasOne(e => e.Batch).WithMany(b => b.Sections).HasForeignKey(e => e.BatchId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ImportBatch).WithMany().HasForeignKey(e => e.ImportBatchId).OnDelete(DeleteBehavior.NoAction);
    }
}
