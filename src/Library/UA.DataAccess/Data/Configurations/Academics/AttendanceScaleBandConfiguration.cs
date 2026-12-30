using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class AttendanceScaleBandConfiguration : AuditableEntityConfiguration<AttendanceScaleBand>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AttendanceScaleBand> builder)
    {
        builder.ToTable("AttendanceScaleBand", "aca", table =>
        {
            table.HasCheckConstraint("CK_AttendanceScaleBand_LowerBound", "[LowerBound] BETWEEN 0 AND 100");
            table.HasCheckConstraint("CK_AttendanceScaleBand_Marks", "[Marks] >= 0");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.LowerBound).HasPrecision(5, 2);
        builder.Property(e => e.Marks).HasPrecision(5, 2);

        builder.HasIndex(e => new { e.AttendanceScaleId, e.LowerBound }).IsUnique();

        builder.HasOne(e => e.AttendanceScale).WithMany(p => p.Bands).HasForeignKey(e => e.AttendanceScaleId).OnDelete(DeleteBehavior.NoAction);

        builder.HasData(AcademicsSeed.AttendanceScaleBands);
    }
}
