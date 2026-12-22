using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class CourseConfiguration : AuditableEntityConfiguration<Course>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("Course", "aca");
        builder.Property(e => e.Code).HasMaxLength(20);

        builder.HasIndex(e => new { e.DepartmentId, e.Code }).IsUnique();

        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.NoAction);
    }
}
