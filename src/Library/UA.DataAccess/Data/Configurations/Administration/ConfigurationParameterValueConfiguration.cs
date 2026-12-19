using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class ConfigurationParameterValueConfiguration : AuditableEntityConfiguration<ConfigurationParameterValue>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ConfigurationParameterValue> builder)
    {
        builder.ToTable("ConfigurationParameterValue", "sec", table =>
        {
            table.HasCheckConstraint("CK_ConfigurationParameterValue_VersionNo", "[VersionNo] >= 1");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Value).HasMaxLength(200);
        builder.Property(e => e.Reason).HasMaxLength(500);

        builder.HasIndex(e => new { e.ConfigurationParameterId, e.DepartmentId, e.VersionNo }, "UX_ConfigurationParameterValue_Version")
            .IsUnique().HasFilter(null);
        builder.HasIndex(e => new { e.ConfigurationParameterId, e.DepartmentId, e.EffectiveFrom }, "UX_ConfigurationParameterValue_Effective")
            .IsUnique().HasFilter("[IsCurrent] = 1");
        builder.HasIndex(e => e.SupersedesId).IsUnique().HasFilter("[SupersedesId] IS NOT NULL");
        builder.HasIndex(e => e.DepartmentId);
        builder.HasIndex(e => e.ApprovalRecordId);

        builder.HasOne(e => e.ConfigurationParameter).WithMany(e => e.Values).HasForeignKey(e => e.ConfigurationParameterId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Supersedes).WithMany().HasForeignKey(e => e.SupersedesId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasData(ConfigurationSeed.Values);
    }
}
