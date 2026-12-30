using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class ClassPeriodSetConfiguration : AuditableEntityConfiguration<ClassPeriodSet>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ClassPeriodSet> builder)
    {
        builder.ToTable("ClassPeriodSet", "aca", table =>
        {
            table.HasCheckConstraint("CK_ClassPeriodSet_VersionNo", "[VersionNo] >= 1");
            table.HasCheckConstraint("CK_ClassPeriodSet_EffectiveFrom", "DAY([EffectiveFrom]) = 1 AND MONTH([EffectiveFrom]) IN (1, 7)");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.IsCurrent).HasDefaultValue(true);
        builder.Property(e => e.Reason).HasMaxLength(500);

        builder.HasIndex(e => new { e.DepartmentId, e.VersionNo }).IsUnique();
        builder.HasIndex(e => new { e.DepartmentId, e.EffectiveFrom }).IsUnique()
            .HasFilter("[IsCurrent] = 1");
        builder.HasIndex(e => e.SupersedesId).IsUnique()
            .HasFilter("[SupersedesId] IS NOT NULL");

        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Supersedes).WithMany().HasForeignKey(e => e.SupersedesId).OnDelete(DeleteBehavior.NoAction);

        builder.HasData(AcademicsSeed.ClassPeriodSets);
    }
}
