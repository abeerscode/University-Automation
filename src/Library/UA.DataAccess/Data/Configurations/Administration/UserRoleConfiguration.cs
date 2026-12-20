using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class UserRoleConfiguration : AuditableEntityConfiguration<UserRole>
{
    protected override void ConfigureEntity(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRole", "sec", table =>
        {
            table.HasCheckConstraint("CK_UserRole_EndDate", "[EndDate] IS NULL OR [EndDate] >= [StartDate]");
            table.HasCheckConstraint("CK_UserRole_Revoked", Checks.BothOrNeither("RevokedAt", "RevocationReason"));
        });
        builder.Property(e => e.RevocationReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.UserAccountId, e.RoleId, e.DepartmentId })
            .IsUnique().HasFilter("[EndDate] IS NULL AND [RevokedAt] IS NULL");
        builder.HasIndex(e => e.UserAccountId);
        builder.HasIndex(e => new { e.RoleId, e.DepartmentId });
        builder.HasIndex(e => e.DepartmentId);
        builder.HasIndex(e => e.ApprovalRecordRoleId)
            .IsUnique().HasFilter("[ApprovalRecordRoleId] IS NOT NULL AND [RevokedAt] IS NULL");

        builder.HasOne(e => e.UserAccount).WithMany(e => e.Roles).HasForeignKey(e => e.UserAccountId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Role).WithMany().HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecordRole).WithMany().HasForeignKey(e => e.ApprovalRecordRoleId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
