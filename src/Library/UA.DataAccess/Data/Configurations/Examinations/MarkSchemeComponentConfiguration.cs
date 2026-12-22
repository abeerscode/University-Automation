using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class MarkSchemeComponentConfiguration : AuditableEntityConfiguration<MarkSchemeComponent>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MarkSchemeComponent> builder)
    {
        builder.ToTable("MarkSchemeComponent", "exm", table =>
        {
            table.HasCheckConstraint("CK_MarkSchemeComponent_ComponentType", Checks.In<MarkComponentType>("ComponentType"));
            table.HasCheckConstraint("CK_MarkSchemeComponent_MaxMarks", "[MaxMarks] > 0 AND [MaxMarks] <= 100");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.MaxMarks).HasPrecision(5, 2);

        builder.HasIndex(e => new { e.MarkSchemeVersionId, e.ComponentType }).IsUnique();

        builder.HasOne(e => e.MarkSchemeVersion).WithMany(v => v.Components).HasForeignKey(e => e.MarkSchemeVersionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasData(AcademicsSeed.MarkSchemeComponents);
    }
}
