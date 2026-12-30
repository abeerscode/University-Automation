using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExamHallConfiguration : AuditableEntityConfiguration<ExamHall>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamHall> builder)
    {
        builder.ToTable("ExamHall", "exm", table =>
        {
            table.HasCheckConstraint("CK_ExamHall_Seats", "[SeatRows] >= 1 AND [SeatColumns] >= 1");
        });

        builder.HasAlternateKey(e => new { e.Id, e.ExamSlotId }).HasName("UX_ExamHall_Id_ExamSlotId");
        builder.HasIndex(e => new { e.ExamSlotId, e.RoomId }).IsUnique()
            .HasFilter("[ReleasedAt] IS NULL");
        builder.HasIndex(e => e.ExamSlotId);
        builder.HasIndex(e => e.RoomId);

        builder.HasOne(e => e.ExamSlot).WithMany(p => p.Halls).HasForeignKey(e => e.ExamSlotId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Room).WithMany().HasForeignKey(e => e.RoomId).OnDelete(DeleteBehavior.NoAction);
    }
}
