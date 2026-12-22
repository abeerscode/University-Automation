using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Faculty;

namespace UA.DataAccess.Data.Configurations.Faculty;

internal sealed class StaffConfiguration : AuditableEntityConfiguration<Staff>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Staff> builder)
    {
        builder.ToTable("Staff", "fac", table =>
            table.HasCheckConstraint("CK_Staff_Place",
                "([DepartmentId] IS NOT NULL AND [OfficeId] IS NULL) OR ([DepartmentId] IS NULL AND [OfficeId] IS NOT NULL)"));
        builder.Property(e => e.Designation).HasMaxLength(100);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => e.EmployeeId).IsUnique();
        builder.HasIndex(e => e.DepartmentId);
        builder.HasIndex(e => e.OfficeId);

        builder.HasOne(e => e.Employee).WithMany().HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Office).WithMany().HasForeignKey(e => e.OfficeId).OnDelete(DeleteBehavior.NoAction);
    }
}
