using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class OfferingConfiguration : AuditableEntityConfiguration<Offering>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Offering> builder)
    {
        builder.ToTable("Offering", "aca", table =>
        {
            table.HasCheckConstraint("CK_Offering_Status", Checks.In<OfferingStatus>("Status"));
            table.HasCheckConstraint("CK_Offering_Cancelled",
                "([Status] = N'Cancelled' AND [CancellationReason] IS NOT NULL) OR ([Status] <> N'Cancelled' AND [CancellationReason] IS NULL)");
        });
        builder.Property(e => e.CancellationReason).HasMaxLength(500);

        // ACA2: the target of the composite keys that hold an offering and its semester together.
        builder.HasAlternateKey(e => new { e.Id, e.AcademicTermId }).HasName("UX_Offering_Id_AcademicTermId");
        builder.HasIndex(e => new { e.AcademicTermId, e.SectionId, e.CurriculumCourseId }).IsUnique();
        builder.HasIndex(e => e.SectionId);
        builder.HasIndex(e => e.CurriculumCourseId);
        builder.HasIndex(e => e.MarkSchemeVersionId);

        builder.HasOne(e => e.AcademicTerm).WithMany().HasForeignKey(e => e.AcademicTermId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Section).WithMany().HasForeignKey(e => e.SectionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.CurriculumCourse).WithMany().HasForeignKey(e => e.CurriculumCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.MarkSchemeVersion).WithMany().HasForeignKey(e => e.MarkSchemeVersionId).OnDelete(DeleteBehavior.NoAction);
    }
}
