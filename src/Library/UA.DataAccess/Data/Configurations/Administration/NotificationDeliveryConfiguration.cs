using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class NotificationDeliveryConfiguration : AuditableEntityConfiguration<NotificationDelivery>
{
    protected override void ConfigureEntity(EntityTypeBuilder<NotificationDelivery> builder)
    {
        builder.ToTable("NotificationDelivery", "sec", table =>
        {
            table.HasCheckConstraint("CK_NotificationDelivery_Channel", "[Channel] IN (N'Email', N'Sms')");
            table.HasCheckConstraint("CK_NotificationDelivery_Status", Checks.In<DeliveryStatus>("Status"));
            table.HasCheckConstraint("CK_NotificationDelivery_AttemptCount", "[AttemptCount] BETWEEN 0 AND 4");
            table.HasCheckConstraint("CK_NotificationDelivery_Sent", "[Status] <> N'Sent' OR [SentAt] IS NOT NULL");
        });
        builder.Property(e => e.Destination).HasMaxLength(256);
        builder.Property(e => e.Subject).HasMaxLength(200);
        builder.Property(e => e.AttemptCount).HasDefaultValue(0);
        builder.Property(e => e.ProviderMessageId).HasMaxLength(100);
        builder.Property(e => e.LastError).HasMaxLength(1000);

        builder.HasIndex(e => new { e.NotificationId, e.Channel }).IsUnique();
        builder.HasIndex(e => e.NextAttemptAt, "IX_NotificationDelivery_Queue").HasFilter("[Status] = N'Queued'");
        builder.HasIndex(e => new { e.Status, e.CreatedAt });
        builder.HasIndex(e => e.VerificationTokenId).HasFilter("[VerificationTokenId] IS NOT NULL");

        builder.HasOne(e => e.Notification).WithMany(e => e.Deliveries).HasForeignKey(e => e.NotificationId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.VerificationToken).WithMany().HasForeignKey(e => e.VerificationTokenId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
