using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ThirdExaminerCaseConfiguration : AuditableEntityConfiguration<ThirdExaminerCase>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ThirdExaminerCase> builder)
    {
        builder.ToTable("ThirdExaminerCase", "exm", table =>
        {
            table.HasCheckConstraint("CK_ThirdExaminerCase_PaperPart", "[PaperPart] IS NULL OR [PaperPart] IN (N'A', N'B')");
            table.HasCheckConstraint("CK_ThirdExaminerCase_Marks", "[FirstMarkId] <> [SecondMarkId]");
        });
        builder.Property(e => e.PaperPart).HasMaxLength(1);

        builder.HasIndex(e => new { e.ExamEntryCourseId, e.PaperPart }).IsUnique()
            .HasFilter("[ClosedAt] IS NULL");
        builder.HasIndex(e => e.ExamEntryCourseId);
        builder.HasIndex(e => e.ExamDutyId);
        builder.HasIndex(e => e.FirstMarkId);
        builder.HasIndex(e => e.SecondMarkId);

        builder.HasOne(e => e.ExamEntryCourse).WithMany().HasForeignKey(e => e.ExamEntryCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.FirstMark).WithMany().HasForeignKey(e => e.FirstMarkId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.SecondMark).WithMany().HasForeignKey(e => e.SecondMarkId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamDuty).WithMany().HasForeignKey(e => e.ExamDutyId).OnDelete(DeleteBehavior.NoAction);
    }
}
