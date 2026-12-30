using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Faculty;

namespace UA.DataAccess.Data.Configurations.Faculty;

internal sealed class OfferingTeacherConfiguration : AuditableEntityConfiguration<OfferingTeacher>
{
    protected override void ConfigureEntity(EntityTypeBuilder<OfferingTeacher> builder)
    {
        builder.ToTable("OfferingTeacher", "fac", table =>
        {
            table.HasCheckConstraint("CK_OfferingTeacher_Ended",
                "([EndedAt] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AssignedAt])");
            table.HasCheckConstraint("CK_OfferingTeacher_Replaces", "[ReplacesId] IS NULL OR [ReplacesId] <> [Id]");
        });
        builder.Property(e => e.EndReason).HasMaxLength(500);

        builder.HasAlternateKey(e => new { e.Id, e.OfferingId }).HasName("UX_OfferingTeacher_Id_OfferingId");
        builder.HasIndex(e => new { e.OfferingId, e.FacultyId }, "UX_OfferingTeacher_OfferingId_FacultyId_Current").IsUnique()
            .HasFilter("[EndedAt] IS NULL");
        builder.HasIndex(e => new { e.ReplacesId, e.OfferingId }).IsUnique()
            .HasFilter("[ReplacesId] IS NOT NULL");
        builder.HasIndex(e => e.OfferingId);
        builder.HasIndex(e => new { e.FacultyId, e.EndedAt });
        builder.HasIndex(e => e.ApprovalRecordId);

        builder.HasOne(e => e.Offering).WithMany(p => p.Teachers).HasForeignKey(e => e.OfferingId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Faculty).WithMany().HasForeignKey(e => e.FacultyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Replaces).WithMany().HasForeignKey(e => new { e.ReplacesId, e.OfferingId })
            .HasPrincipalKey(p => new { p.Id, p.OfferingId }).OnDelete(DeleteBehavior.NoAction);
    }
}
