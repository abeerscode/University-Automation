using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class StudentWorkMarkConfiguration : AuditableEntityConfiguration<StudentWorkMark>
{
    protected override void ConfigureEntity(EntityTypeBuilder<StudentWorkMark> builder)
    {
        builder.ToTable("StudentWorkMark", "exm", table =>
        {
            table.HasCheckConstraint("CK_StudentWorkMark_ComponentType", "[ComponentType] IN (N'Report', N'Presentation')");
            table.HasCheckConstraint("CK_StudentWorkMark_Marks", "[Marks] >= 0 AND [Marks] = FLOOR([Marks])");
            table.HasCheckConstraint("CK_StudentWorkMark_Change",
                "([SupersedesId] IS NULL AND [ChangeReason] IS NULL) OR ([SupersedesId] IS NOT NULL AND [ChangeReason] IS NOT NULL)");
        });
        builder.Property(e => e.Marks).HasPrecision(5, 2);
        builder.Property(e => e.IsCurrent).HasDefaultValue(true);
        builder.Property(e => e.ChangeReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.ExamEntryCourseId, e.StudentWorkDutyId, e.ComponentType }, "UX_StudentWorkMark_Current").IsUnique()
            .HasFilter("[IsCurrent] = 1");
        builder.HasIndex(e => e.SupersedesId).IsUnique()
            .HasFilter("[SupersedesId] IS NOT NULL");
        builder.HasIndex(e => e.ExamEntryCourseId);
        builder.HasIndex(e => e.StudentWorkDutyId);

        builder.HasOne(e => e.ExamEntryCourse).WithMany(p => p.WorkMarks).HasForeignKey(e => e.ExamEntryCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.StudentWorkDuty).WithMany(p => p.Marks).HasForeignKey(e => e.StudentWorkDutyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Supersedes).WithMany().HasForeignKey(e => e.SupersedesId).OnDelete(DeleteBehavior.NoAction);
    }
}
