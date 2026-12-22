using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Faculty.Enums;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.DataAccess.Data.Configurations.Faculty;

internal sealed class FacultyConfiguration : AuditableEntityConfiguration<FacultyMember>
{
    protected override void ConfigureEntity(EntityTypeBuilder<FacultyMember> builder)
    {
        builder.ToTable("Faculty", "fac", table =>
        {
            table.HasCheckConstraint("CK_Faculty_Designation", Checks.In<Designation>("Designation"));
            table.HasCheckConstraint("CK_Faculty_FacultyType", Checks.In<FacultyType>("FacultyType"));
        });
        builder.Property(e => e.Specialisation).HasMaxLength(500);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => e.EmployeeId).IsUnique();
        builder.HasIndex(e => new { e.DepartmentId, e.Designation });
        builder.HasIndex(e => e.FacultyType);

        builder.HasOne(e => e.Employee).WithMany().HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.NoAction);
    }
}
