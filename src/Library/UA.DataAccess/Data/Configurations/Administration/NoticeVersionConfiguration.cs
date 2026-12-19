using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class NoticeVersionConfiguration : AuditableEntityConfiguration<NoticeVersion>
{
    protected override void ConfigureEntity(EntityTypeBuilder<NoticeVersion> builder)
    {
        builder.ToTable("NoticeVersion", "sec", table =>
        {
            table.HasCheckConstraint("CK_NoticeVersion_Status", Checks.In<NoticeStatus>("Status"));
            table.HasCheckConstraint("CK_NoticeVersion_NotOwnApproval",
                "[DecidedBy] IS NULL OR [DecidedBy] <> [CreatedBy]");
            table.HasCheckConstraint("CK_NoticeVersion_PublicApproved",
                "[IsPublic] = 0 OR [Status] NOT IN (N'Published', N'Replaced') OR [DecidedBy] IS NOT NULL");
            table.HasCheckConstraint("CK_NoticeVersion_Decided", Checks.BothOrNeither("DecidedBy", "DecidedAt"));
            table.HasCheckConstraint("CK_NoticeVersion_Rejected",
                "[Status] <> N'Rejected' OR ([DecidedBy] IS NOT NULL AND [DecisionNote] IS NOT NULL)");
            table.HasCheckConstraint("CK_NoticeVersion_Published",
                "[Status] NOT IN (N'Published', N'Replaced') OR [PublishedAt] IS NOT NULL");
        });
        builder.Property(e => e.Title).HasMaxLength(300);
        builder.Property(e => e.DecisionNote).HasMaxLength(500);

        builder.HasIndex(e => new { e.NoticeId, e.VersionNo }).IsUnique();
        builder.HasIndex(e => e.NoticeId, "UX_NoticeVersion_Published").IsUnique().HasFilter("[Status] = N'Published'");
        builder.HasIndex(e => new { e.Status, e.PublishedAt });
        builder.HasIndex(e => new { e.DepartmentId, e.Status });
        builder.HasIndex(e => e.DecidedBy);

        builder.HasOne(e => e.Notice).WithMany(e => e.Versions).HasForeignKey(e => e.NoticeId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.DecidedByUser).WithMany().HasForeignKey(e => e.DecidedBy)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
