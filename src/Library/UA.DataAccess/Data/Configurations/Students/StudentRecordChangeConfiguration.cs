using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Students;

namespace UA.DataAccess.Data.Configurations.Students;

internal sealed class StudentRecordChangeConfiguration : AuditableEntityConfiguration<StudentRecordChange>
{
    protected override void ConfigureEntity(EntityTypeBuilder<StudentRecordChange> builder)
    {
        builder.ToTable("StudentRecordChange", "stu");
        builder.Property(e => e.Reason).HasMaxLength(500);

        builder.HasIndex(e => e.StudentId);
        builder.HasIndex(e => e.ApprovalRecordId);

        builder.HasOne(e => e.Student).WithMany(e => e.RecordChanges).HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
    }
}
