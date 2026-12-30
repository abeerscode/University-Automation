using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class AttendanceRecordConfiguration : AuditableEntityConfiguration<AttendanceRecord>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("AttendanceRecord", "aca", table =>
        {
            table.HasCheckConstraint("CK_AttendanceRecord_Status", Checks.In<AttendanceStatus>("Status"));
        });

        builder.HasIndex(e => new { e.ClassSessionId, e.RegistrationCourseId }).IsUnique();
        builder.HasIndex(e => new { e.ClassSessionId, e.OfferingId });
        builder.HasIndex(e => new { e.RegistrationCourseId, e.OfferingId }).IncludeProperties(e => e.Status);

        builder.HasOne(e => e.ClassSession).WithMany(p => p.Records).HasForeignKey(e => new { e.ClassSessionId, e.OfferingId })
            .HasPrincipalKey(p => new { p.Id, p.OfferingId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.RegistrationCourse).WithMany(p => p.AttendanceRecords).HasForeignKey(e => new { e.RegistrationCourseId, e.OfferingId })
            .HasPrincipalKey(p => new { p.Id, p.OfferingId }).OnDelete(DeleteBehavior.NoAction);
    }
}
