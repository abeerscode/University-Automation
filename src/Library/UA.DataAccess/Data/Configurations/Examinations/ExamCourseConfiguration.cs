using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExamCourseConfiguration : AuditableEntityConfiguration<ExamCourse>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamCourse> builder)
    {
        builder.ToTable("ExamCourse", "exm");

        builder.HasAlternateKey(e => new { e.Id, e.ExamEventId }).HasName("UX_ExamCourse_Id_ExamEventId");
        builder.HasIndex(e => new { e.ExamEventId, e.CurriculumCourseId }).IsUnique()
            .HasFilter("[CancelledAt] IS NULL");
        builder.HasIndex(e => e.ExamEventId);
        builder.HasIndex(e => e.ExamCommitteeId);
        builder.HasIndex(e => e.CurriculumCourseId);
        builder.HasIndex(e => e.MarkSchemeVersionId);

        builder.HasOne(e => e.ExamEvent).WithMany(p => p.Courses).HasForeignKey(e => e.ExamEventId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamCommittee).WithMany(p => p.Courses).HasForeignKey(e => e.ExamCommitteeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.CurriculumCourse).WithMany().HasForeignKey(e => e.CurriculumCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.MarkSchemeVersion).WithMany().HasForeignKey(e => e.MarkSchemeVersionId).OnDelete(DeleteBehavior.NoAction);
    }
}
