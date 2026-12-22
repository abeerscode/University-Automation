using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class ProgramConfiguration : AuditableEntityConfiguration<Program>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Program> builder)
    {
        builder.ToTable("Program", "aca");
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Code).HasMaxLength(20);
        builder.Property(e => e.Name).HasMaxLength(200);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.Name).IsUnique();
        // One active program per department (ACA1, open point 1).
        builder.HasIndex(e => e.DepartmentId, "UX_Program_DepartmentId").IsUnique().HasFilter("[IsActive] = 1");
        builder.HasIndex(e => e.DepartmentId, "IX_Program_DepartmentId");

        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.NoAction);

        builder.HasData(AcademicsSeed.Programs);
    }
}
