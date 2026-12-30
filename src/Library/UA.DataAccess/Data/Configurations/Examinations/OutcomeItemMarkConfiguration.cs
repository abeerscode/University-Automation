using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class OutcomeItemMarkConfiguration : AuditableEntityConfiguration<OutcomeItemMark>
{
    protected override void ConfigureEntity(EntityTypeBuilder<OutcomeItemMark> builder)
    {
        builder.ToTable("OutcomeItemMark", "exm", table =>
        {
            table.HasCheckConstraint("CK_OutcomeItemMark_Marks", "[Marks] >= 0");
        });
        builder.Property(e => e.StudentId).HasColumnType("char(8)");
        builder.Property(e => e.Marks).HasPrecision(5, 2);

        builder.HasIndex(e => new { e.OutcomeItemId, e.StudentId }).IsUnique();
        builder.HasIndex(e => e.StudentId);

        builder.HasOne(e => e.OutcomeItem).WithMany(p => p.Marks).HasForeignKey(e => e.OutcomeItemId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
    }
}
