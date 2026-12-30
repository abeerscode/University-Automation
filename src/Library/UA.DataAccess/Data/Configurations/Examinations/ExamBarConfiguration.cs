using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExamBarConfiguration : AuditableEntityConfiguration<ExamBar>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamBar> builder)
    {
        builder.ToTable("ExamBar", "exm", table =>
        {
            table.HasCheckConstraint("CK_ExamBar_Lifted",
                "([LiftedAt] IS NULL AND [LiftReason] IS NULL AND [LiftApprovalRecordId] IS NULL) OR ([LiftedAt] IS NOT NULL AND [LiftReason] IS NOT NULL AND [LiftApprovalRecordId] IS NOT NULL)");
        });
        builder.Property(e => e.StudentId).HasColumnType("char(8)");
        builder.Property(e => e.Reason).HasMaxLength(500);
        builder.Property(e => e.LiftReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.StudentId, e.ExamEventId }).IsUnique()
            .HasFilter("[LiftedAt] IS NULL");
        builder.HasIndex(e => e.StudentId);
        builder.HasIndex(e => e.ExamEventId);
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.LiftApprovalRecordId);

        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamEvent).WithMany().HasForeignKey(e => e.ExamEventId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.LiftApprovalRecord).WithMany().HasForeignKey(e => e.LiftApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
    }
}
