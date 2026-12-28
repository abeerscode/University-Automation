using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Students;
using UA.Entities.Students.Enums;

namespace UA.DataAccess.Data.Configurations.Students;

internal sealed class StudentPriorExamConfiguration : AuditableEntityConfiguration<StudentPriorExam>
{
    protected override void ConfigureEntity(EntityTypeBuilder<StudentPriorExam> builder)
    {
        builder.ToTable("StudentPriorExam", "stu", table =>
        {
            table.HasCheckConstraint("CK_StudentPriorExam_ExamLevel", Checks.In<ExamLevel>("ExamLevel"));
            table.HasCheckConstraint("CK_StudentPriorExam_ExamName",
                "([ExamLevel] = N'SSC' AND [ExamName] IN (N'SSC', N'Dakhil', N'OLevel', N'Foreign')) OR "
                + "([ExamLevel] = N'HSC' AND [ExamName] IN (N'HSC', N'Alim', N'Diploma', N'ALevel', N'Foreign'))");
            table.HasCheckConstraint("CK_StudentPriorExam_PassingYear", "[PassingYear] BETWEEN 1980 AND 2100");
            table.HasCheckConstraint("CK_StudentPriorExam_Gpa", "[Gpa] BETWEEN 0 AND 5");
        });
        builder.Property(e => e.Board).HasMaxLength(150);
        builder.Property(e => e.RollNo).HasMaxLength(30);
        builder.Property(e => e.RegistrationNo).HasMaxLength(30);
        builder.Property(e => e.GroupName).HasMaxLength(50);
        builder.Property(e => e.Gpa).HasPrecision(3, 2);

        builder.HasIndex(e => new { e.StudentId, e.ExamLevel }).IsUnique();

        builder.HasOne(e => e.Student).WithMany(e => e.PriorExams).HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
    }
}
