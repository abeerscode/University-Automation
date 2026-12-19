using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class NotificationTemplateConfiguration : AuditableEntityConfiguration<NotificationTemplate>
{
    protected override void ConfigureEntity(EntityTypeBuilder<NotificationTemplate> builder)
    {
        builder.ToTable("NotificationTemplate", "sec", table =>
        {
            table.HasCheckConstraint("CK_NotificationTemplate_Channel", Checks.In<NotificationChannel>("Channel"));
            table.HasCheckConstraint("CK_NotificationTemplate_Subject", "[Channel] = N'Sms' OR [Subject] IS NOT NULL");
            table.HasCheckConstraint("CK_NotificationTemplate_InAppEnabled",
                "[Channel] <> N'InApp' OR [IsEnabled] = 1");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Subject).HasMaxLength(200);

        builder.HasIndex(e => new { e.NotificationEventId, e.Channel }).IsUnique();

        builder.HasOne(e => e.NotificationEvent).WithMany(e => e.Templates).HasForeignKey(e => e.NotificationEventId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasData(NotificationSeed.Templates);
    }
}
