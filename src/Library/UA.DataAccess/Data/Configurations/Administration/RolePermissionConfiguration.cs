using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class RolePermissionConfiguration : AuditableEntityConfiguration<RolePermission>
{
    protected override void ConfigureEntity(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("RolePermission", "sec");
        builder.Property(e => e.Id).HasReservedSeedIds();

        builder.HasIndex(e => new { e.RoleId, e.PermissionId }).IsUnique();
        builder.HasIndex(e => e.PermissionId);

        builder.HasOne(e => e.Role).WithMany(e => e.Permissions).HasForeignKey(e => e.RoleId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Permission).WithMany().HasForeignKey(e => e.PermissionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasData(AdministrationSeed.RolePermissions);
        builder.HasData(AcademicsSeed.RolePermissions);
        builder.HasData(FacultySeed.RolePermissions);
        builder.HasData(StudentsSeed.RolePermissions);
        builder.HasData(FinanceSeed.RolePermissions);
        builder.HasData(ExaminationsSeed.RolePermissions);
    }
}
