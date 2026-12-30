using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Faculty;

namespace UA.DataAccess.Data.Configurations.Faculty;

internal sealed class MentorAssignmentConfiguration : AuditableEntityConfiguration<MentorAssignment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MentorAssignment> builder)
    {
        builder.ToTable("MentorAssignment", "fac", table =>
        {
            table.HasCheckConstraint("CK_MentorAssignment_Ended",
                "([EndedAt] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AssignedAt])");
        });
        builder.Property(e => e.EndReason).HasMaxLength(500);

        builder.HasIndex(e => e.SectionId, "UX_MentorAssignment_SectionId_Current").IsUnique()
            .HasFilter("[EndedAt] IS NULL");
        builder.HasIndex(e => new { e.SectionId, e.AssignedAt });
        builder.HasIndex(e => new { e.FacultyId, e.EndedAt });

        builder.HasOne(e => e.Section).WithMany(p => p.Mentors).HasForeignKey(e => e.SectionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Faculty).WithMany().HasForeignKey(e => e.FacultyId).OnDelete(DeleteBehavior.NoAction);
    }
}
