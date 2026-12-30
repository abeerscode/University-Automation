using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExamCommitteeConfiguration : AuditableEntityConfiguration<ExamCommittee>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamCommittee> builder)
    {
        builder.ToTable("ExamCommittee", "exm");

        builder.HasIndex(e => new { e.BatchId, e.AcademicTermId }).IsUnique();
        builder.HasIndex(e => e.AcademicTermId);
        builder.HasIndex(e => e.ApprovalRecordId);

        builder.HasOne(e => e.Batch).WithMany().HasForeignKey(e => e.BatchId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.AcademicTerm).WithMany().HasForeignKey(e => e.AcademicTermId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
    }
}
