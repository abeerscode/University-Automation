using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExamSlotConfiguration : AuditableEntityConfiguration<ExamSlot>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamSlot> builder)
    {
        builder.ToTable("ExamSlot", "exm", table =>
        {
            table.HasCheckConstraint("CK_ExamSlot_Time", "[EndTime] > [StartTime]");
        });
        builder.Property(e => e.StartTime).HasPrecision(0);
        builder.Property(e => e.EndTime).HasPrecision(0);

        builder.HasAlternateKey(e => new { e.Id, e.ExamEventId }).HasName("UX_ExamSlot_Id_ExamEventId");
        builder.HasIndex(e => new { e.ExamEventId, e.ExamDate, e.StartTime, e.EndTime }).IsUnique()
            .HasFilter("[CancelledAt] IS NULL");
        builder.HasIndex(e => e.ExamEventId);
        builder.HasIndex(e => e.ExamDate);

        builder.HasOne(e => e.ExamEvent).WithMany(p => p.Slots).HasForeignKey(e => e.ExamEventId).OnDelete(DeleteBehavior.NoAction);
    }
}
