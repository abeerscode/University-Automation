using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Faculty;

namespace UA.DataAccess.Data.Configurations.Faculty;

internal sealed class FacultyQualificationConfiguration : AuditableEntityConfiguration<FacultyQualification>
{
    protected override void ConfigureEntity(EntityTypeBuilder<FacultyQualification> builder)
    {
        builder.ToTable("FacultyQualification", "fac", table =>
            table.HasCheckConstraint("CK_FacultyQualification_AwardedYear", "[AwardedYear] IS NULL OR [AwardedYear] BETWEEN 1950 AND 2100"));
        builder.Property(e => e.Degree).HasMaxLength(100);
        builder.Property(e => e.Subject).HasMaxLength(200);
        builder.Property(e => e.Institution).HasMaxLength(200);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        // Without a filter: two lines without a subject are duplicates too.
        builder.HasIndex(e => new { e.FacultyId, e.Degree, e.Institution, e.Subject }, "UX_FacultyQualification").IsUnique().HasFilter(null);

        builder.HasOne(e => e.Faculty).WithMany(f => f.Qualifications).HasForeignKey(e => e.FacultyId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
