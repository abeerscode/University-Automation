using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class NotificationConfiguration : AuditableEntityConfiguration<Notification>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notification", "sec");
        builder.Property(e => e.EventKey).HasMaxLength(150);
        builder.Property(e => e.Title).HasMaxLength(200);
        builder.Property(e => e.LinkPath).HasMaxLength(500);

        builder.HasIndex(e => new { e.RecipientId, e.NotificationEventId, e.EventKey }).IsUnique();
        builder.HasIndex(e => new { e.RecipientId, e.CreatedAt });
        builder.HasIndex(e => e.RecipientId, "IX_Notification_RecipientId_Unread").HasFilter("[ReadAt] IS NULL");
        builder.HasIndex(e => e.NotificationEventId);
        builder.HasIndex(e => e.CreatedAt);

        builder.HasOne(e => e.Recipient).WithMany().HasForeignKey(e => e.RecipientId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.NotificationEvent).WithMany().HasForeignKey(e => e.NotificationEventId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
