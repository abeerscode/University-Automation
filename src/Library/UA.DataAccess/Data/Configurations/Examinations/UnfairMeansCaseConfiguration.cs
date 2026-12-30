using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class UnfairMeansCaseConfiguration : AuditableEntityConfiguration<UnfairMeansCase>
{
    protected override void ConfigureEntity(EntityTypeBuilder<UnfairMeansCase> builder)
    {
        builder.ToTable("UnfairMeansCase", "exm", table =>
        {
            table.HasCheckConstraint("CK_UnfairMeansCase_Effect", Checks.In<UnfairMeansEffect>("Effect"));
            table.HasCheckConstraint("CK_UnfairMeansCase_Decided", Checks.BothOrNeither("Effect", "ApprovalRecordId"));
            table.HasCheckConstraint("CK_UnfairMeansCase_Status",
                "[StudentStatusHistoryId] IS NULL OR [Effect] IN (N'SemesterCancelled', N'SuspendedForPeriod', N'Expelled')");
        });
        builder.Property(e => e.Description).HasMaxLength(2000);

        builder.HasIndex(e => e.ExamEntryCourseId).IsUnique()
            .HasFilter("[Effect] IS NULL");
        builder.HasIndex(e => e.ExamEntryCourseId, "IX_UnfairMeansCase_ExamEntryCourseId");
        builder.HasIndex(e => e.Effect);
        builder.HasIndex(e => e.ReportDocumentId);
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.StudentStatusHistoryId);

        builder.HasOne(e => e.ExamEntryCourse).WithMany().HasForeignKey(e => e.ExamEntryCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ReportDocument).WithMany().HasForeignKey(e => e.ReportDocumentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.StudentStatusHistory).WithMany().HasForeignKey(e => e.StudentStatusHistoryId).OnDelete(DeleteBehavior.NoAction);
    }
}
