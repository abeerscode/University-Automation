using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;

namespace UA.DataAccess.Data.Configurations.Faculty;

internal sealed class OfferingTeacherDutyConfiguration : AuditableEntityConfiguration<OfferingTeacherDuty>
{
    protected override void ConfigureEntity(EntityTypeBuilder<OfferingTeacherDuty> builder)
    {
        builder.ToTable("OfferingTeacherDuty", "fac", table =>
        {
            table.HasCheckConstraint("CK_OfferingTeacherDuty_ComponentType",
                "[ComponentType] IN (N'ContinuousAssessment', N'SemesterFinal', N'LabPerformance', N'FinalLabTest', N'VivaVoce', N'Report', N'Presentation')");
            table.HasCheckConstraint("CK_OfferingTeacherDuty_PaperPart",
                "([ComponentType] = N'SemesterFinal' AND [PaperPart] IS NOT NULL AND [PaperPart] IN (N'A', N'B')) OR ([ComponentType] <> N'SemesterFinal' AND [PaperPart] IS NULL)");
            table.HasCheckConstraint("CK_OfferingTeacherDuty_Ended", "[EndedAt] IS NULL OR [EndedAt] >= [AssignedAt]");
        });
        builder.Property(e => e.PaperPart).HasMaxLength(1);

        builder.HasIndex(e => new { e.OfferingId, e.ComponentType, e.PaperPart }, "UX_OfferingTeacherDuty_OfferingId_ComponentType_PaperPart_Current").IsUnique()
            .HasFilter("[EndedAt] IS NULL");
        builder.HasIndex(e => new { e.OfferingTeacherId, e.OfferingId });

        builder.HasOne(e => e.OfferingTeacher).WithMany(p => p.Duties).HasForeignKey(e => new { e.OfferingTeacherId, e.OfferingId })
            .HasPrincipalKey(p => new { p.Id, p.OfferingId }).OnDelete(DeleteBehavior.NoAction);
    }
}
