using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class RegistrationCourseConfiguration : AuditableEntityConfiguration<RegistrationCourse>
{
    protected override void ConfigureEntity(EntityTypeBuilder<RegistrationCourse> builder)
    {
        builder.ToTable("RegistrationCourse", "aca", table =>
        {
            table.HasCheckConstraint("CK_RegistrationCourse_Removed", Checks.BothOrNeither("RemovedAt", "RemovalReason"));
        });
        builder.Property(e => e.RemovalReason).HasMaxLength(500);

        builder.HasAlternateKey(e => new { e.Id, e.OfferingId }).HasName("UX_RegistrationCourse_Id_OfferingId");
        builder.HasIndex(e => new { e.RegistrationId, e.OfferingId }).IsUnique();
        builder.HasIndex(e => new { e.RegistrationId, e.AcademicTermId });
        builder.HasIndex(e => new { e.OfferingId, e.AcademicTermId });

        builder.HasOne(e => e.Registration).WithMany(p => p.Courses).HasForeignKey(e => new { e.RegistrationId, e.AcademicTermId })
            .HasPrincipalKey(p => new { p.Id, p.AcademicTermId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Offering).WithMany().HasForeignKey(e => new { e.OfferingId, e.AcademicTermId })
            .HasPrincipalKey(p => new { p.Id, p.AcademicTermId }).OnDelete(DeleteBehavior.NoAction);
    }
}
