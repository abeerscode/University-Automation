using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class ApprovalTypeConfiguration : AuditableEntityConfiguration<ApprovalType>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ApprovalType> builder)
    {
        builder.ToTable("ApprovalType", "sec");
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Code).HasMaxLength(10);
        builder.Property(e => e.Name).HasMaxLength(150);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.Name).IsUnique();

        builder.HasData(AdministrationSeed.ApprovalTypes);
    }
}
