using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class InCourseMarkConfiguration : AuditableEntityConfiguration<InCourseMark>
{
    protected override void ConfigureEntity(EntityTypeBuilder<InCourseMark> builder)
    {
        builder.ToTable("InCourseMark", "exm", table =>
        {
            table.HasCheckConstraint("CK_InCourseMark_Marks",
                "([IsAbsent] = 1 AND [Marks] IS NULL) OR ([IsAbsent] = 0 AND [Marks] IS NOT NULL AND [Marks] >= 0)");
            table.HasCheckConstraint("CK_InCourseMark_MakeUp", "[MakeUpTestId] IS NULL OR [IsAbsent] = 0");
        });
        builder.Property(e => e.StudentId).HasColumnType("char(8)");
        builder.Property(e => e.Marks).HasPrecision(5, 2);

        builder.HasIndex(e => new { e.InCourseAssessmentId, e.StudentId }).IsUnique();
        builder.HasIndex(e => e.StudentId);
        builder.HasIndex(e => e.MakeUpTestId).IsUnique()
            .HasFilter("[MakeUpTestId] IS NOT NULL");

        builder.HasOne(e => e.InCourseAssessment).WithMany(p => p.Marks).HasForeignKey(e => e.InCourseAssessmentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.MakeUpTest).WithMany().HasForeignKey(e => e.MakeUpTestId).OnDelete(DeleteBehavior.NoAction);
    }
}
