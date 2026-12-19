using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class DepartmentConfiguration : AuditableEntityConfiguration<Department>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Department", "aca", table =>
        {
            table.HasCheckConstraint("CK_Department_IdCode", "[IdCode] LIKE '[0-9][0-9]'");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Code).HasMaxLength(10);
        builder.Property(e => e.IdCode).HasMaxLength(2);
        builder.Property(e => e.Name).HasMaxLength(150);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.IdCode).IsUnique();
        builder.HasIndex(e => e.Name).IsUnique();

        builder.HasData(AcademicsSeed.Departments);
    }
}
