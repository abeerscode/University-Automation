using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class ConfigurationParameterConfiguration : AuditableEntityConfiguration<ConfigurationParameter>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ConfigurationParameter> builder)
    {
        builder.ToTable("ConfigurationParameter", "sec", table =>
        {
            table.HasCheckConstraint("CK_ConfigurationParameter_Code", Checks.ModulePrefix("Code"));
            table.HasCheckConstraint("CK_ConfigurationParameter_DataType", Checks.In<ParameterDataType>("DataType"));
            table.HasCheckConstraint("CK_ConfigurationParameter_AppliesFrom",
                Checks.In<ParameterAppliesFrom>("AppliesFrom"));
            table.HasCheckConstraint("CK_ConfigurationParameter_Range",
                "[MinValue] IS NULL OR [MaxValue] IS NULL OR [MinValue] <= [MaxValue]");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Code).HasMaxLength(100);
        builder.Property(e => e.Name).HasMaxLength(200);
        builder.Property(e => e.Unit).HasMaxLength(30);
        builder.Property(e => e.MinValue).HasPrecision(18, 2);
        builder.Property(e => e.MaxValue).HasPrecision(18, 2);
        builder.Property(e => e.RequirementId).HasMaxLength(20);

        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.OwnerRoleId);
        builder.HasIndex(e => e.AuthorityBodyId);

        builder.HasOne(e => e.OwnerRole).WithMany().HasForeignKey(e => e.OwnerRoleId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.AuthorityBody).WithMany().HasForeignKey(e => e.AuthorityBodyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasData(ConfigurationSeed.Parameters);
    }
}
