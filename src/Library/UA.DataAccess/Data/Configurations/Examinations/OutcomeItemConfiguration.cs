using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class OutcomeItemConfiguration : AuditableEntityConfiguration<OutcomeItem>
{
    protected override void ConfigureEntity(EntityTypeBuilder<OutcomeItem> builder)
    {
        builder.ToTable("OutcomeItem", "exm", table =>
        {
            table.HasCheckConstraint("CK_OutcomeItem_ComponentType",
                "[ComponentType] IN (N'ContinuousAssessment', N'SemesterFinal', N'LabPerformance', N'FinalLabTest', N'VivaVoce', N'Report', N'Presentation')");
            table.HasCheckConstraint("CK_OutcomeItem_MaxMarks", "[MaxMarks] > 0 AND [MaxMarks] <= 100");
            table.HasCheckConstraint("CK_OutcomeItem_Question", "[QuestionLabel] IS NULL OR [ComponentType] = N'SemesterFinal'");
            table.HasCheckConstraint("CK_OutcomeItem_Source", "[InCourseAssessmentId] IS NULL OR [QuestionLabel] IS NULL");
        });
        builder.Property(e => e.QuestionLabel).HasMaxLength(20);
        builder.Property(e => e.MaxMarks).HasPrecision(5, 2);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => new { e.OfferingId, e.CourseOutcomeId, e.ComponentType, e.InCourseAssessmentId, e.QuestionLabel }, "UX_OutcomeItem").IsUnique().HasFilter(null);
        builder.HasIndex(e => e.CourseOutcomeId);
        builder.HasIndex(e => e.InCourseAssessmentId);

        builder.HasOne(e => e.Offering).WithMany().HasForeignKey(e => e.OfferingId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.CourseOutcome).WithMany().HasForeignKey(e => e.CourseOutcomeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.InCourseAssessment).WithMany().HasForeignKey(e => e.InCourseAssessmentId).OnDelete(DeleteBehavior.NoAction);
    }
}
