using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class MarkSchemeVersionConfiguration : AuditableEntityConfiguration<MarkSchemeVersion>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MarkSchemeVersion> builder)
    {
        builder.ToTable("MarkSchemeVersion", "exm", table =>
        {
            table.HasCheckConstraint("CK_MarkSchemeVersion_VersionNo", "[VersionNo] >= 1");
            table.HasCheckConstraint("CK_MarkSchemeVersion_EffectiveFrom",
                "DAY([EffectiveFrom]) = 1 AND MONTH([EffectiveFrom]) IN (1, 7)");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.IsCurrent).HasDefaultValue(true);
        builder.Property(e => e.Reason).HasMaxLength(500);

        builder.HasIndex(e => new { e.MarkSchemeId, e.VersionNo }).IsUnique();
        builder.HasIndex(e => new { e.MarkSchemeId, e.EffectiveFrom }, "UX_MarkSchemeVersion_MarkSchemeId_EffectiveFrom")
            .IsUnique().HasFilter("[IsCurrent] = 1");
        builder.HasIndex(e => e.SupersedesId).IsUnique().HasFilter("[SupersedesId] IS NOT NULL");
        builder.HasIndex(e => e.ApprovalRecordId);

        builder.HasOne(e => e.MarkScheme).WithMany(m => m.Versions).HasForeignKey(e => e.MarkSchemeId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Supersedes).WithMany().HasForeignKey(e => e.SupersedesId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);

        builder.HasData(AcademicsSeed.MarkSchemeVersions);
    }
}
