using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class RoleConfiguration : AuditableEntityConfiguration<Role>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Role", "sec", table =>
        {
            table.HasCheckConstraint("CK_Role_ScopeType", Checks.In<RoleScopeType>("ScopeType"));
            table.HasCheckConstraint("CK_Role_GrantedThrough", Checks.In<RoleGrant>("GrantedThrough"));
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Code).HasMaxLength(50);
        builder.Property(e => e.Name).HasMaxLength(100);

        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.Name).IsUnique();

        builder.HasData(AdministrationSeed.Roles);
    }
}
