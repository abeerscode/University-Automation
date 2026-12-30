using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class SeatAllocationConfiguration : AuditableEntityConfiguration<SeatAllocation>
{
    protected override void ConfigureEntity(EntityTypeBuilder<SeatAllocation> builder)
    {
        builder.ToTable("SeatAllocation", "exm", table =>
        {
            table.HasCheckConstraint("CK_SeatAllocation_Seat",
                "([ExamHallId] IS NULL AND [SeatRow] IS NULL AND [SeatColumn] IS NULL) OR ([ExamHallId] IS NOT NULL AND [SeatRow] IS NOT NULL AND [SeatColumn] IS NOT NULL AND [SeatRow] >= 1 AND [SeatColumn] >= 1)");
        });

        builder.HasIndex(e => e.ExamEntryCourseId).IsUnique();
        builder.HasIndex(e => new { e.ExamHallId, e.SeatRow, e.SeatColumn }, "UX_SeatAllocation_Seat").IsUnique()
            .HasFilter("[ExamHallId] IS NOT NULL");
        builder.HasIndex(e => new { e.ExamSittingId, e.ExamSlotId });
        builder.HasIndex(e => new { e.ExamHallId, e.ExamSlotId });

        builder.HasOne(e => e.ExamEntryCourse).WithOne().HasForeignKey<SeatAllocation>(e => e.ExamEntryCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamSitting).WithMany().HasForeignKey(e => new { e.ExamSittingId, e.ExamSlotId })
            .HasPrincipalKey(p => new { p.Id, p.ExamSlotId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamHall).WithMany(p => p.Seats).HasForeignKey(e => new { e.ExamHallId, e.ExamSlotId })
            .HasPrincipalKey(p => new { p.Id, p.ExamSlotId }).OnDelete(DeleteBehavior.NoAction);
    }
}
