using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExamEventConfiguration : AuditableEntityConfiguration<ExamEvent>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamEvent> builder)
    {
        builder.ToTable("ExamEvent", "exm", table =>
        {
            table.HasCheckConstraint("CK_ExamEvent_EventType", Checks.In<ExamEventType>("EventType"));
            table.HasCheckConstraint("CK_ExamEvent_Cancelled", Checks.BothOrNeither("CancelledAt", "CancellationReason"));
        });
        builder.Property(e => e.Name).HasMaxLength(200);
        builder.Property(e => e.CancellationReason).HasMaxLength(500);

        builder.HasIndex(e => e.Name).IsUnique()
            .HasFilter("[CancelledAt] IS NULL");
        builder.HasIndex(e => new { e.AcademicTermId, e.EventType }).IsUnique()
            .HasFilter("[CancelledAt] IS NULL");
        builder.HasIndex(e => e.AcademicTermId);

        builder.HasOne(e => e.AcademicTerm).WithMany().HasForeignKey(e => e.AcademicTermId).OnDelete(DeleteBehavior.NoAction);
    }
}
