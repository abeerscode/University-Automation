using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class SecurityIncidentConfiguration : AuditableEntityConfiguration<SecurityIncident>
{
    protected override void ConfigureEntity(EntityTypeBuilder<SecurityIncident> builder)
    {
        builder.ToTable("SecurityIncident", "sec", table =>
        {
            table.HasCheckConstraint("CK_SecurityIncident_Severity", Checks.In<IncidentSeverity>("Severity"));
            table.HasCheckConstraint("CK_SecurityIncident_Resolved",
                "[ResolvedAt] IS NULL OR [ActionTaken] IS NOT NULL");
        });
        builder.Property(e => e.Cause).HasMaxLength(500);
        builder.Property(e => e.ActionTaken).HasMaxLength(1000);
        builder.Property(e => e.SourceAddress).HasMaxLength(45);

        builder.HasIndex(e => e.OccurredAt);
        builder.HasIndex(e => new { e.Severity, e.OccurredAt });
        builder.HasIndex(e => e.UserAccountId);

        builder.HasOne(e => e.UserAccount).WithMany().HasForeignKey(e => e.UserAccountId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
