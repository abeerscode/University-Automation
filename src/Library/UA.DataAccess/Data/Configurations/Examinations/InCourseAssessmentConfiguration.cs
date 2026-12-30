using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class InCourseAssessmentConfiguration : AuditableEntityConfiguration<InCourseAssessment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<InCourseAssessment> builder)
    {
        builder.ToTable("InCourseAssessment", "exm", table =>
        {
            table.HasCheckConstraint("CK_InCourseAssessment_Kind", Checks.In<AssessmentKind>("Kind"));
            table.HasCheckConstraint("CK_InCourseAssessment_ComponentType",
                "[ComponentType] IN (N'ContinuousAssessment', N'LabPerformance', N'FinalLabTest', N'VivaVoce', N'Report', N'Presentation')");
            table.HasCheckConstraint("CK_InCourseAssessment_KindOfComponent",
                "([Kind] = N'WholeComponent' AND [ComponentType] <> N'ContinuousAssessment') OR ([Kind] <> N'WholeComponent' AND [ComponentType] = N'ContinuousAssessment')");
            table.HasCheckConstraint("CK_InCourseAssessment_AssessmentNo", "[AssessmentNo] >= 1");
            table.HasCheckConstraint("CK_InCourseAssessment_MaxMarks", "[MaxMarks] > 0 AND [MaxMarks] <= 100");
        });
        builder.Property(e => e.MaxMarks).HasPrecision(5, 2);

        builder.HasAlternateKey(e => new { e.Id, e.OfferingId }).HasName("UX_InCourseAssessment_Id_OfferingId");
        builder.HasIndex(e => new { e.OfferingId, e.ComponentType, e.AssessmentNo }).IsUnique()
            .HasFilter("[CancelledAt] IS NULL");
        builder.HasIndex(e => e.OfferingId);

        builder.HasOne(e => e.Offering).WithMany().HasForeignKey(e => e.OfferingId).OnDelete(DeleteBehavior.NoAction);
    }
}
