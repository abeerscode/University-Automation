using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;

namespace UA.DataAccess.Data.Configurations.Faculty;

internal sealed class EmployeeConfiguration : AuditableEntityConfiguration<Employee>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employee", "fac", table =>
        {
            table.HasCheckConstraint("CK_Employee_Status", Checks.In<EmployeeStatus>("Status"));
            table.HasCheckConstraint("CK_Employee_EmployeeReference", "LEN([EmployeeReference]) > 0");
        });
        builder.Property(e => e.EmployeeReference).HasMaxLength(30);
        builder.Property(e => e.NameEnglish).HasMaxLength(200);
        builder.Property(e => e.NameBangla).HasMaxLength(200);

        builder.HasIndex(e => e.EmployeeReference).IsUnique();
        builder.HasIndex(e => e.UserAccountId).IsUnique();
        builder.HasIndex(e => e.NameEnglish);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.PhotoDocumentId);

        builder.HasOne(e => e.UserAccount).WithMany().HasForeignKey(e => e.UserAccountId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.PhotoDocument).WithMany().HasForeignKey(e => e.PhotoDocumentId).OnDelete(DeleteBehavior.NoAction);
    }
}
