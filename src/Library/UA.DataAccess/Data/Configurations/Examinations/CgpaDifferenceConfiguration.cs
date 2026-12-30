using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class CgpaDifferenceConfiguration : AuditableEntityConfiguration<CgpaDifference>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CgpaDifference> builder)
    {
        builder.ToTable("CgpaDifference", "exm", table =>
        {
            table.HasCheckConstraint("CK_CgpaDifference_Differs", "[OfficialCgpa] <> [ComputedCgpa]");
            table.HasCheckConstraint("CK_CgpaDifference_Points", "[OfficialCgpa] BETWEEN 0 AND 4 AND [ComputedCgpa] BETWEEN 0 AND 4");
            table.HasCheckConstraint("CK_CgpaDifference_Settled",
                "([SettledBy] IS NULL AND [SettledAt] IS NULL AND [SettlementNote] IS NULL) OR ([SettledBy] IS NOT NULL AND [SettledAt] IS NOT NULL AND [SettlementNote] IS NOT NULL)");
        });
        builder.Property(e => e.StudentId).HasColumnType("char(8)");
        builder.Property(e => e.OfficialCgpa).HasPrecision(3, 2);
        builder.Property(e => e.ComputedCgpa).HasPrecision(3, 2);
        builder.Property(e => e.SettlementNote).HasMaxLength(500);

        builder.HasIndex(e => e.SemesterResultId).IsUnique();
        builder.HasIndex(e => e.StudentId);
        builder.HasIndex(e => new { e.ImportBatchId, e.SettledAt });
        builder.HasIndex(e => e.SettledBy);

        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ImportBatch).WithMany().HasForeignKey(e => e.ImportBatchId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.SemesterResult).WithOne().HasForeignKey<CgpaDifference>(e => e.SemesterResultId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.SettledByUser).WithMany().HasForeignKey(e => e.SettledBy).OnDelete(DeleteBehavior.NoAction);
    }
}
