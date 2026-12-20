using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class ApprovalRecordDepartmentConfiguration : AuditableEntityConfiguration<ApprovalRecordDepartment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ApprovalRecordDepartment> builder)
    {
        builder.ToTable("ApprovalRecordDepartment", "sec");

        builder.HasIndex(e => new { e.ApprovalRecordId, e.DepartmentId }).IsUnique();
        builder.HasIndex(e => e.DepartmentId);

        builder.HasOne(e => e.ApprovalRecord).WithMany(e => e.Departments).HasForeignKey(e => e.ApprovalRecordId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
