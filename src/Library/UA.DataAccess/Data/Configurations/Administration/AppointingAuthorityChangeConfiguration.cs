using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class AppointingAuthorityChangeConfiguration : AuditableEntityConfiguration<AppointingAuthorityChange>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AppointingAuthorityChange> builder)
    {
        builder.ToTable("AppointingAuthorityChange", "sec", table =>
        {
            table.HasCheckConstraint("CK_AppointingAuthorityChange_ChangeType", Checks.In<AuthorityChangeType>("ChangeType"));
            table.HasCheckConstraint("CK_AppointingAuthorityChange_Status", Checks.In<AuthorityChangeStatus>("Status"));
            table.HasCheckConstraint("CK_AppointingAuthorityChange_Decision",
                "([Status] = N'Pending' AND [DecidedById] IS NULL AND [DecidedAt] IS NULL) OR " +
                "([Status] <> N'Pending' AND [DecidedById] IS NOT NULL AND [DecidedAt] IS NOT NULL AND [DecidedAt] >= [RequestedAt])");
            table.HasCheckConstraint("CK_AppointingAuthorityChange_NotOwnConfirmation",
                "[Status] = N'Pending' OR ([Status] IN (N'Confirmed', N'Rejected') AND [DecidedById] <> [RequestedById]) OR " +
                "([Status] = N'Withdrawn' AND [DecidedById] = [RequestedById])");
            table.HasCheckConstraint("CK_AppointingAuthorityChange_RejectNote",
                "([Status] <> N'Rejected' OR [DecisionNote] IS NOT NULL) AND ([Status] <> N'Pending' OR [DecisionNote] IS NULL)");
        });
        builder.Property(e => e.Reason).HasMaxLength(500);
        builder.Property(e => e.DecisionNote).HasMaxLength(500);

        // Four indexes on the same column: each filter is a rule of its own, so each needs its own name.
        builder.HasIndex(e => e.AppointingAuthorityId, "UX_AppointingAuthorityChange_AppointingAuthorityId_Pending").IsUnique()
            .HasFilter("[Status] = N'Pending'");
        builder.HasIndex(e => e.AppointingAuthorityId, "UX_AppointingAuthorityChange_AppointingAuthorityId_Add").IsUnique()
            .HasFilter("[ChangeType] = N'Add'");
        builder.HasIndex(e => e.AppointingAuthorityId, "UX_AppointingAuthorityChange_AppointingAuthorityId_End").IsUnique()
            .HasFilter("[ChangeType] = N'End' AND [Status] = N'Confirmed'");
        builder.HasIndex(e => e.AppointingAuthorityId, "IX_AppointingAuthorityChange_AppointingAuthorityId");
        builder.HasIndex(e => new { e.Status, e.RequestedAt });
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.RequestedById);
        builder.HasIndex(e => e.DecidedById);

        builder.HasOne(e => e.AppointingAuthority).WithMany(e => e.Changes).HasForeignKey(e => e.AppointingAuthorityId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.RequestedBy).WithMany().HasForeignKey(e => e.RequestedById).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.DecidedBy).WithMany().HasForeignKey(e => e.DecidedById).OnDelete(DeleteBehavior.NoAction);
    }
}
