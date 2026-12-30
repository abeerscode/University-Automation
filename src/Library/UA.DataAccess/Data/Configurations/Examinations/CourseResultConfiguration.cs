using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class CourseResultConfiguration : AuditableEntityConfiguration<CourseResult>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CourseResult> builder)
    {
        builder.ToTable("CourseResult", "exm", table =>
        {
            table.HasCheckConstraint("CK_CourseResult_EntryType", Checks.In<ExamEntryType>("EntryType"));
            table.HasCheckConstraint("CK_CourseResult_Cause", Checks.In<CourseResultCause>("Cause"));
            table.HasCheckConstraint("CK_CourseResult_Status", Checks.In<CourseResultStatus>("Status"));
            table.HasCheckConstraint("CK_CourseResult_AttemptNo", "[AttemptNo] >= 1");
            table.HasCheckConstraint("CK_CourseResult_VersionNo", "[VersionNo] >= 1");
            table.HasCheckConstraint("CK_CourseResult_Grade",
                "([Status] = N'Graded' AND [TotalMarks] IS NOT NULL AND [LetterGrade] IS NOT NULL AND [GradePoint] IS NOT NULL AND [GradingScaleId] IS NOT NULL) OR ([Status] IN (N'Absent', N'Expelled') AND [LetterGrade] IS NOT NULL AND [LetterGrade] = N'F' AND [GradePoint] IS NOT NULL AND [GradePoint] = 0) OR ([Status] IN (N'Withheld', N'Incomplete') AND [TotalMarks] IS NULL AND [LetterGrade] IS NULL AND [GradePoint] IS NULL) OR [Status] = N'Cancelled'");
            table.HasCheckConstraint("CK_CourseResult_Total", "[TotalMarks] IS NULL OR [TotalMarks] BETWEEN 0 AND 100");
            table.HasCheckConstraint("CK_CourseResult_GradePoint", "[GradePoint] IS NULL OR [GradePoint] BETWEEN 0 AND 4");
            table.HasCheckConstraint("CK_CourseResult_Version",
                "([VersionNo] = 1 AND [SupersedesId] IS NULL) OR ([VersionNo] <> 1 AND [SupersedesId] IS NOT NULL)");
            table.HasCheckConstraint("CK_CourseResult_Reason",
                "[Cause] IN (N'Publication', N'Completion', N'Migration') OR [Reason] IS NOT NULL");
            table.HasCheckConstraint("CK_CourseResult_Approval",
                "[Cause] IN (N'Publication', N'Completion', N'Migration', N'UnfairMeansReport') OR [ApprovalRecordId] IS NOT NULL");
            table.HasCheckConstraint("CK_CourseResult_Report", "[Cause] <> N'UnfairMeansReport' OR [Status] = N'Withheld'");
            table.HasCheckConstraint("CK_CourseResult_Source",
                "[ImportBatchId] IS NOT NULL OR ([ExamEntryCourseId] IS NOT NULL AND [ResultSheetId] IS NOT NULL)");
        });
        builder.Property(e => e.StudentId).HasColumnType("char(8)");
        builder.Property(e => e.IsCurrent).HasDefaultValue(true);
        builder.Property(e => e.TotalMarks).HasPrecision(5, 2);
        builder.Property(e => e.LetterGrade).HasMaxLength(5);
        builder.Property(e => e.GradePoint).HasPrecision(3, 2);
        builder.Property(e => e.Credits).HasPrecision(4, 1);
        builder.Property(e => e.Reason).HasMaxLength(500);

        builder.HasIndex(e => new { e.StudentId, e.CurriculumCourseId, e.AttemptNo }, "UX_CourseResult_Current").IsUnique()
            .HasFilter("[IsCurrent] = 1");
        builder.HasIndex(e => new { e.StudentId, e.CurriculumCourseId, e.AttemptNo, e.VersionNo }, "UX_CourseResult_Version").IsUnique();
        builder.HasIndex(e => e.SupersedesId).IsUnique()
            .HasFilter("[SupersedesId] IS NOT NULL");
        builder.HasIndex(e => new { e.StudentId, e.AcademicTermId });
        builder.HasIndex(e => new { e.CurriculumCourseId, e.LetterGrade });
        builder.HasIndex(e => e.AcademicTermId);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.ExamEntryCourseId);
        builder.HasIndex(e => e.ResultSheetId);
        builder.HasIndex(e => e.GradingScaleId);
        builder.HasIndex(e => e.AttendanceScaleId);
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.ImportBatchId);

        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.CurriculumCourse).WithMany().HasForeignKey(e => e.CurriculumCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.AcademicTerm).WithMany().HasForeignKey(e => e.AcademicTermId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamEntryCourse).WithMany().HasForeignKey(e => e.ExamEntryCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ResultSheet).WithMany(p => p.CourseResults).HasForeignKey(e => e.ResultSheetId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Supersedes).WithMany().HasForeignKey(e => e.SupersedesId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.GradingScale).WithMany().HasForeignKey(e => e.GradingScaleId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.AttendanceScale).WithMany().HasForeignKey(e => e.AttendanceScaleId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ImportBatch).WithMany().HasForeignKey(e => e.ImportBatchId).OnDelete(DeleteBehavior.NoAction);
    }
}
