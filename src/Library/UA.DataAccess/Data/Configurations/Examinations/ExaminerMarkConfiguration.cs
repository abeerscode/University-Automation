using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExaminerMarkConfiguration : AuditableEntityConfiguration<ExaminerMark>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExaminerMark> builder)
    {
        builder.ToTable("ExaminerMark", "exm", table =>
        {
            table.HasCheckConstraint("CK_ExaminerMark_ComponentType",
                "[ComponentType] IN (N'SemesterFinal', N'FinalLabTest', N'VivaVoce')");
            table.HasCheckConstraint("CK_ExaminerMark_Marks", "[Marks] >= 0 AND [Marks] = FLOOR([Marks])");
            table.HasCheckConstraint("CK_ExaminerMark_Change", Checks.BothOrNeither("SupersedesId", "ChangeReason"));
        });
        builder.Property(e => e.Marks).HasPrecision(5, 2);
        builder.Property(e => e.IsCurrent).HasDefaultValue(true);
        builder.Property(e => e.ChangeReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.ExamEntryCourseId, e.ExamDutyId, e.ComponentType }, "UX_ExaminerMark_Current").IsUnique()
            .HasFilter("[IsCurrent] = 1");
        builder.HasIndex(e => e.SupersedesId).IsUnique()
            .HasFilter("[SupersedesId] IS NOT NULL");
        builder.HasIndex(e => e.ExamEntryCourseId);
        builder.HasIndex(e => new { e.ExamDutyId, e.SubmittedAt });

        builder.HasOne(e => e.ExamEntryCourse).WithMany(p => p.ExaminerMarks).HasForeignKey(e => e.ExamEntryCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamDuty).WithMany().HasForeignKey(e => e.ExamDutyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Supersedes).WithMany().HasForeignKey(e => e.SupersedesId).OnDelete(DeleteBehavior.NoAction);
    }
}
