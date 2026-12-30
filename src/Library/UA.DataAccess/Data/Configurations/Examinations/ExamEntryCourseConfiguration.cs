using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExamEntryCourseConfiguration : AuditableEntityConfiguration<ExamEntryCourse>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamEntryCourse> builder)
    {
        builder.ToTable("ExamEntryCourse", "exm", table =>
        {
            table.HasCheckConstraint("CK_ExamEntryCourse_EntryType", Checks.In<ExamEntryType>("EntryType"));
            table.HasCheckConstraint("CK_ExamEntryCourse_Source",
                "([EntryType] = N'Regular' AND [OfferingId] IS NOT NULL AND [EarlierResultId] IS NULL) OR ([EntryType] <> N'Regular' AND [OfferingId] IS NULL AND [EarlierResultId] IS NOT NULL)");
            table.HasCheckConstraint("CK_ExamEntryCourse_Absence", Checks.BothOrNeither("IsAbsent", "AbsenceRecordedAt"));
        });

        builder.HasIndex(e => new { e.ExamEntryFormId, e.ExamCourseId, e.EarlierResultId }, "UX_ExamEntryCourse_Line").IsUnique()
            .HasFilter("[RemovedAt] IS NULL");
        builder.HasIndex(e => new { e.ExamEntryFormId, e.ExamEventId });
        builder.HasIndex(e => new { e.ExamCourseId, e.ExamEventId });
        builder.HasIndex(e => e.EntryType);
        builder.HasIndex(e => e.OfferingId);
        builder.HasIndex(e => e.EarlierResultId);
        builder.HasIndex(e => e.MarkingSectionId);
        builder.HasIndex(e => e.CourseFeeDueId);
        builder.HasIndex(e => new { e.MakeUpSittingId, e.ExamCourseId });

        builder.HasOne(e => e.Offering).WithMany().HasForeignKey(e => e.OfferingId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.EarlierResult).WithMany().HasForeignKey(e => e.EarlierResultId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.MarkingSection).WithMany().HasForeignKey(e => e.MarkingSectionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.CourseFeeDue).WithMany().HasForeignKey(e => e.CourseFeeDueId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamEntryForm).WithMany(p => p.Courses).HasForeignKey(e => new { e.ExamEntryFormId, e.ExamEventId })
            .HasPrincipalKey(p => new { p.Id, p.ExamEventId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamCourse).WithMany(p => p.Entries).HasForeignKey(e => new { e.ExamCourseId, e.ExamEventId })
            .HasPrincipalKey(p => new { p.Id, p.ExamEventId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.MakeUpSitting).WithMany().HasForeignKey(e => new { e.MakeUpSittingId, e.ExamCourseId })
            .HasPrincipalKey(p => new { p.Id, p.ExamCourseId }).OnDelete(DeleteBehavior.NoAction);
    }
}
