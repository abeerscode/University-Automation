using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExamSittingConfiguration : AuditableEntityConfiguration<ExamSitting>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamSitting> builder)
    {
        builder.ToTable("ExamSitting", "exm");

        builder.HasAlternateKey(e => new { e.Id, e.ExamSlotId }).HasName("UX_ExamSitting_Id_ExamSlotId");
        builder.HasAlternateKey(e => new { e.Id, e.ExamCourseId }).HasName("UX_ExamSitting_Id_ExamCourseId");
        builder.HasIndex(e => e.ExamCourseId, "UX_ExamSitting_ExamCourseId_Ordinary").IsUnique()
            .HasFilter("[IsMakeUp] = 0 AND [CancelledAt] IS NULL");
        builder.HasIndex(e => new { e.ExamSlotId, e.ExamCourseId }).IsUnique()
            .HasFilter("[CancelledAt] IS NULL");
        builder.HasIndex(e => new { e.ExamSlotId, e.ExamEventId });
        builder.HasIndex(e => new { e.ExamCourseId, e.ExamEventId });

        builder.HasOne(e => e.ExamSlot).WithMany(p => p.Sittings).HasForeignKey(e => new { e.ExamSlotId, e.ExamEventId })
            .HasPrincipalKey(p => new { p.Id, p.ExamEventId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamCourse).WithMany(p => p.Sittings).HasForeignKey(e => new { e.ExamCourseId, e.ExamEventId })
            .HasPrincipalKey(p => new { p.Id, p.ExamEventId }).OnDelete(DeleteBehavior.NoAction);
    }
}
