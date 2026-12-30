using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class CourseResultComponentConfiguration : AuditableEntityConfiguration<CourseResultComponent>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CourseResultComponent> builder)
    {
        builder.ToTable("CourseResultComponent", "exm", table =>
        {
            table.HasCheckConstraint("CK_CourseResultComponent_ComponentType", Checks.In<MarkComponentType>("ComponentType"));
            table.HasCheckConstraint("CK_CourseResultComponent_Marks", "[Marks] BETWEEN 0 AND [MaxMarks]");
        });
        builder.Property(e => e.MaxMarks).HasPrecision(5, 2);
        builder.Property(e => e.Marks).HasPrecision(5, 2);

        builder.HasIndex(e => new { e.CourseResultId, e.ComponentType }).IsUnique();

        builder.HasOne(e => e.CourseResult).WithMany(p => p.Components).HasForeignKey(e => e.CourseResultId).OnDelete(DeleteBehavior.NoAction);
    }
}
