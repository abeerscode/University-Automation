using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class InvigilationDutyConfiguration : AuditableEntityConfiguration<InvigilationDuty>
{
    protected override void ConfigureEntity(EntityTypeBuilder<InvigilationDuty> builder)
    {
        builder.ToTable("InvigilationDuty", "exm", table =>
        {
            table.HasCheckConstraint("CK_InvigilationDuty_Ended",
                "([EndedAt] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AssignedAt])");
        });
        builder.Property(e => e.EndReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.ExamSlotId, e.FacultyId }).IsUnique()
            .HasFilter("[EndedAt] IS NULL");
        builder.HasIndex(e => new { e.ExamHallId, e.ExamSlotId });
        builder.HasIndex(e => new { e.FacultyId, e.EndedAt });

        builder.HasOne(e => e.Faculty).WithMany().HasForeignKey(e => e.FacultyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamHall).WithMany(p => p.Invigilators).HasForeignKey(e => new { e.ExamHallId, e.ExamSlotId })
            .HasPrincipalKey(p => new { p.Id, p.ExamSlotId }).OnDelete(DeleteBehavior.NoAction);
    }
}
