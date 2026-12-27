using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class ApprovingBodyConfiguration : AuditableEntityConfiguration<ApprovingBody>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ApprovingBody> builder)
    {
        builder.ToTable("ApprovingBody", "sec");
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Code).HasMaxLength(10);
        builder.Property(e => e.Name).HasMaxLength(100);

        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.Name).IsUnique();
        builder.HasIndex(e => e.OfficeRoleId);

        builder.HasOne(e => e.OfficeRole).WithMany().HasForeignKey(e => e.OfficeRoleId).OnDelete(DeleteBehavior.NoAction);

        builder.HasData(AdministrationSeed.ApprovingBodies);
    }
}
