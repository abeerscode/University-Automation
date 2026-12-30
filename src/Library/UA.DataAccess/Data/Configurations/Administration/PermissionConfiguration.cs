using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class PermissionConfiguration : AuditableEntityConfiguration<Permission>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permission", "sec", table =>
        {
            table.HasCheckConstraint("CK_Permission_Code", Checks.ModulePrefix("Code"));
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Code).HasMaxLength(100);
        builder.Property(e => e.Name).HasMaxLength(150);

        builder.HasIndex(e => e.Code).IsUnique();

        builder.HasData(AdministrationSeed.Permissions);
        builder.HasData(AcademicsSeed.Permissions);
        builder.HasData(FacultySeed.Permissions);
        builder.HasData(StudentsSeed.Permissions);
        builder.HasData(FinanceSeed.Permissions);
        builder.HasData(ExaminationsSeed.Permissions);
    }
}
