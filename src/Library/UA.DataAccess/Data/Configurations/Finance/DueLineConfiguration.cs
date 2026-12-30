using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class DueLineConfiguration : AuditableEntityConfiguration<DueLine>
{
    protected override void ConfigureEntity(EntityTypeBuilder<DueLine> builder)
    {
        builder.ToTable("DueLine", "fin", table =>
        {
            table.HasCheckConstraint("CK_DueLine_Quantity", "[Quantity] >= 1");
        });

        builder.HasIndex(e => new { e.DueId, e.FeeRateId }).IsUnique();
        builder.HasIndex(e => e.FeeRateId);

        builder.HasOne(e => e.Due).WithMany(p => p.Lines).HasForeignKey(e => e.DueId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.FeeRate).WithMany().HasForeignKey(e => e.FeeRateId).OnDelete(DeleteBehavior.NoAction);
    }
}
