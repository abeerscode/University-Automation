using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExamDutyConfiguration : AuditableEntityConfiguration<ExamDuty>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamDuty> builder)
    {
        builder.ToTable("ExamDuty", "exm", table =>
        {
            table.HasCheckConstraint("CK_ExamDuty_DutyType", Checks.In<ExamDutyType>("DutyType"));
            table.HasCheckConstraint("CK_ExamDuty_Person",
                "([FacultyId] IS NOT NULL AND [ExternalExaminerId] IS NULL) OR ([FacultyId] IS NULL AND [ExternalExaminerId] IS NOT NULL)");
            table.HasCheckConstraint("CK_ExamDuty_Course",
                "([DutyType] = N'Tabulator' AND [ExamCourseId] IS NULL) OR ([DutyType] <> N'Tabulator' AND [ExamCourseId] IS NOT NULL)");
            table.HasCheckConstraint("CK_ExamDuty_PaperPart",
                "[PaperPart] IS NULL OR ([PaperPart] IN (N'A', N'B') AND [DutyType] IN (N'QuestionSetter', N'FirstExaminer', N'SecondExaminer', N'ThirdExaminer'))");
            table.HasCheckConstraint("CK_ExamDuty_Section", "[SectionId] IS NULL OR [DutyType] IN (N'FirstExaminer', N'SecondExaminer')");
            table.HasCheckConstraint("CK_ExamDuty_Ended",
                "([EndedAt] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AssignedAt])");
        });
        builder.Property(e => e.PaperPart).HasMaxLength(1);
        builder.Property(e => e.EndReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.ExamCourseId, e.DutyType, e.PaperPart, e.SectionId }, "UX_ExamDuty_Examiner").IsUnique()
            .HasFilter("[EndedAt] IS NULL AND [DutyType] IN (N'FirstExaminer', N'SecondExaminer')");
        builder.HasIndex(e => new { e.ExamCommitteeId, e.ExamCourseId, e.DutyType, e.PaperPart, e.SectionId, e.FacultyId }, "UX_ExamDuty_Faculty").IsUnique()
            .HasFilter("[EndedAt] IS NULL AND [FacultyId] IS NOT NULL");
        builder.HasIndex(e => new { e.ExamCommitteeId, e.ExamCourseId, e.DutyType, e.PaperPart, e.SectionId, e.ExternalExaminerId }, "UX_ExamDuty_External").IsUnique()
            .HasFilter("[EndedAt] IS NULL AND [ExternalExaminerId] IS NOT NULL");
        builder.HasIndex(e => new { e.ExamCommitteeId, e.DutyType });
        builder.HasIndex(e => e.ExamCourseId);
        builder.HasIndex(e => e.SectionId);
        builder.HasIndex(e => new { e.FacultyId, e.EndedAt });
        builder.HasIndex(e => new { e.ExternalExaminerId, e.EndedAt });

        builder.HasOne(e => e.ExamCommittee).WithMany(p => p.Duties).HasForeignKey(e => e.ExamCommitteeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamCourse).WithMany(p => p.Duties).HasForeignKey(e => e.ExamCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Section).WithMany().HasForeignKey(e => e.SectionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Faculty).WithMany().HasForeignKey(e => e.FacultyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExternalExaminer).WithMany().HasForeignKey(e => e.ExternalExaminerId).OnDelete(DeleteBehavior.NoAction);
    }
}
