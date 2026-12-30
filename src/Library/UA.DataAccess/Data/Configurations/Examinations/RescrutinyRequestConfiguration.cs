using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class RescrutinyRequestConfiguration : AuditableEntityConfiguration<RescrutinyRequest>
{
    protected override void ConfigureEntity(EntityTypeBuilder<RescrutinyRequest> builder)
    {
        builder.ToTable("RescrutinyRequest", "exm", table =>
        {
            table.HasCheckConstraint("CK_RescrutinyRequest_Outcome", Checks.In<RescrutinyOutcome>("Outcome"));
            table.HasCheckConstraint("CK_RescrutinyRequest_Decided", Checks.BothOrNeither("Outcome", "DecidedAt"));
            table.HasCheckConstraint("CK_RescrutinyRequest_New", "[NewCourseResultId] IS NULL OR [Outcome] = N'Changed'");
        });
        builder.Property(e => e.OutcomeNote).HasMaxLength(1000);

        builder.HasIndex(e => e.CourseResultId, "UX_RescrutinyRequest_CourseResultId_Open").IsUnique()
            .HasFilter("[Outcome] IS NULL");
        builder.HasIndex(e => e.CourseResultId, "IX_RescrutinyRequest_CourseResultId");
        builder.HasIndex(e => e.Outcome);
        builder.HasIndex(e => e.FeeDueId).IsUnique();
        builder.HasIndex(e => e.NewCourseResultId).IsUnique()
            .HasFilter("[NewCourseResultId] IS NOT NULL");

        builder.HasOne(e => e.CourseResult).WithMany().HasForeignKey(e => e.CourseResultId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.FeeDue).WithOne().HasForeignKey<RescrutinyRequest>(e => e.FeeDueId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.NewCourseResult).WithOne().HasForeignKey<RescrutinyRequest>(e => e.NewCourseResultId).OnDelete(DeleteBehavior.NoAction);
    }
}
