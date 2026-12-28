using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Students;
using UA.Entities.Students.Enums;

namespace UA.DataAccess.Data.Configurations.Students;

internal sealed class StudentPlacementConfiguration : AuditableEntityConfiguration<StudentPlacement>
{
    protected override void ConfigureEntity(EntityTypeBuilder<StudentPlacement> builder)
    {
        builder.ToTable("StudentPlacement", "stu", table =>
        {
            table.HasCheckConstraint("CK_StudentPlacement_Cause", Checks.In<PlacementCause>("Cause"));
            table.HasCheckConstraint("CK_StudentPlacement_Approval",
                "([Cause] IN (N'Admission', N'Migration') AND [CorrectsId] IS NULL) OR ([ApprovalRecordId] IS NOT NULL AND [Reason] IS NOT NULL)");
        });
        builder.Property(e => e.Reason).HasMaxLength(500);

        builder.HasIndex(e => new { e.StudentId, e.StartDate });
        builder.HasIndex(e => new { e.SectionId, e.StartDate });
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.StudentId, "UX_StudentPlacement_First").IsUnique()
            .HasFilter("[Cause] IN (N'Admission', N'Migration') AND [CorrectsId] IS NULL");
        builder.HasIndex(e => e.CorrectsId).IsUnique().HasFilter("[CorrectsId] IS NOT NULL");

        builder.HasOne(e => e.Student).WithMany(e => e.Placements).HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Section).WithMany().HasForeignKey(e => e.SectionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Corrects).WithMany().HasForeignKey(e => e.CorrectsId).OnDelete(DeleteBehavior.NoAction);
    }
}
