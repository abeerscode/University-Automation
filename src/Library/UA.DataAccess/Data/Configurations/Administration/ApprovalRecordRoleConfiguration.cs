using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class ApprovalRecordRoleConfiguration : AuditableEntityConfiguration<ApprovalRecordRole>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ApprovalRecordRole> builder)
    {
        builder.ToTable("ApprovalRecordRole", "sec");

        // No filter: a university-wide role (no department) may stand in an order only once too.
        builder.HasIndex(e => new { e.ApprovalRecordId, e.UserAccountId, e.RoleId, e.DepartmentId }).IsUnique().HasFilter(null);
        builder.HasIndex(e => e.UserAccountId);
        builder.HasIndex(e => e.RoleId);
        builder.HasIndex(e => e.DepartmentId);

        builder.HasOne(e => e.ApprovalRecord).WithMany(e => e.Roles).HasForeignKey(e => e.ApprovalRecordId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.UserAccount).WithMany().HasForeignKey(e => e.UserAccountId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Role).WithMany().HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.NoAction);
    }
}
