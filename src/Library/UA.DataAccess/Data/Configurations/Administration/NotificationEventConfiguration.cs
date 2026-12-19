using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class NotificationEventConfiguration : AuditableEntityConfiguration<NotificationEvent>
{
    protected override void ConfigureEntity(EntityTypeBuilder<NotificationEvent> builder)
    {
        builder.ToTable("NotificationEvent", "sec", table =>
        {
            table.HasCheckConstraint("CK_NotificationEvent_Code", Checks.ModulePrefix("Code"));
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Code).HasMaxLength(100);
        builder.Property(e => e.Name).HasMaxLength(200);

        builder.HasIndex(e => e.Code).IsUnique();

        builder.HasData(NotificationSeed.Events);
    }
}
