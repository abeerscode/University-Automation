using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class AppointingAuthorityConfiguration : AuditableEntityConfiguration<AppointingAuthority>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AppointingAuthority> builder)
    {
        builder.ToTable("AppointingAuthority", "sec", table =>
        {
            table.HasCheckConstraint("CK_AppointingAuthority_AppointmentKind", Checks.In<AppointmentKind>("AppointmentKind"));
            table.HasCheckConstraint("CK_AppointingAuthority_Status", Checks.In<AppointingAuthorityStatus>("Status"));
            table.HasCheckConstraint("CK_AppointingAuthority_Dates",
                "(([Status] IN (N'InForce', N'Ended') AND [InForceFrom] IS NOT NULL) OR ([Status] NOT IN (N'InForce', N'Ended') AND [InForceFrom] IS NULL)) " +
                "AND (([Status] = N'Ended' AND [EndedAt] IS NOT NULL AND [EndedAt] >= [InForceFrom]) OR ([Status] <> N'Ended' AND [EndedAt] IS NULL))");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();

        // One live entry per body, role and kind; the ended and refused ones stay as history (BR-42).
        builder.HasIndex(e => new { e.AppointmentKind, e.RoleId, e.ApprovingBodyId }).IsUnique()
            .HasFilter("[Status] IN (N'Proposed', N'InForce')");
        builder.HasIndex(e => e.RoleId);
        builder.HasIndex(e => e.ApprovingBodyId);

        builder.HasOne(e => e.Role).WithMany().HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovingBody).WithMany().HasForeignKey(e => e.ApprovingBodyId).OnDelete(DeleteBehavior.NoAction);

        builder.HasData(AdministrationSeed.AppointingAuthorities);
    }
}
