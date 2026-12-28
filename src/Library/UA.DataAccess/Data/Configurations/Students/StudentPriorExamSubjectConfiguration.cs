using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Students;

namespace UA.DataAccess.Data.Configurations.Students;

internal sealed class StudentPriorExamSubjectConfiguration : AuditableEntityConfiguration<StudentPriorExamSubject>
{
    protected override void ConfigureEntity(EntityTypeBuilder<StudentPriorExamSubject> builder)
    {
        builder.ToTable("StudentPriorExamSubject", "stu");
        builder.Property(e => e.SubjectName).HasMaxLength(100);
        builder.Property(e => e.LetterGrade).HasMaxLength(5);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => new { e.StudentPriorExamId, e.SubjectName }).IsUnique();

        builder.HasOne(e => e.StudentPriorExam).WithMany(e => e.Subjects).HasForeignKey(e => e.StudentPriorExamId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
