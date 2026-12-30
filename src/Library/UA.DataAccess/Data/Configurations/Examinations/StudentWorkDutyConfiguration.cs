using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class StudentWorkDutyConfiguration : AuditableEntityConfiguration<StudentWorkDuty>
{
    protected override void ConfigureEntity(EntityTypeBuilder<StudentWorkDuty> builder)
    {
        builder.ToTable("StudentWorkDuty", "exm", table =>
        {
            table.HasCheckConstraint("CK_StudentWorkDuty_DutyType", Checks.In<StudentWorkDutyType>("DutyType"));
            table.HasCheckConstraint("CK_StudentWorkDuty_Person",
                "([FacultyId] IS NOT NULL AND [ExternalExaminerId] IS NULL) OR ([FacultyId] IS NULL AND [ExternalExaminerId] IS NOT NULL)");
            table.HasCheckConstraint("CK_StudentWorkDuty_Title", "[Title] IS NULL OR [DutyType] = N'Supervisor'");
            table.HasCheckConstraint("CK_StudentWorkDuty_Ended",
                "([EndedAt] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AssignedAt])");
        });
        builder.Property(e => e.StudentId).HasColumnType("char(8)");
        builder.Property(e => e.Title).HasMaxLength(500);
        builder.Property(e => e.EndReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.StudentId, e.CurriculumCourseId, e.DutyType }, "UX_StudentWorkDuty_Examiner").IsUnique()
            .HasFilter("[EndedAt] IS NULL AND [DutyType] <> N'BoardMember'");
        builder.HasIndex(e => new { e.StudentId, e.CurriculumCourseId, e.DutyType, e.FacultyId }, "UX_StudentWorkDuty_Faculty").IsUnique()
            .HasFilter("[EndedAt] IS NULL AND [FacultyId] IS NOT NULL");
        builder.HasIndex(e => new { e.StudentId, e.CurriculumCourseId, e.DutyType, e.ExternalExaminerId }, "UX_StudentWorkDuty_External").IsUnique()
            .HasFilter("[EndedAt] IS NULL AND [ExternalExaminerId] IS NOT NULL");
        builder.HasIndex(e => e.StudentId);
        builder.HasIndex(e => e.CurriculumCourseId);
        builder.HasIndex(e => new { e.FacultyId, e.EndedAt });
        builder.HasIndex(e => new { e.ExternalExaminerId, e.EndedAt });

        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.CurriculumCourse).WithMany().HasForeignKey(e => e.CurriculumCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Faculty).WithMany().HasForeignKey(e => e.FacultyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExternalExaminer).WithMany().HasForeignKey(e => e.ExternalExaminerId).OnDelete(DeleteBehavior.NoAction);
    }
}
