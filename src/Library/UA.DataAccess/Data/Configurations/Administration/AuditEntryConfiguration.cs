using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.HasKey(e => e.Id);
        builder.ToTable("AuditEntry", "sec", table =>
        {
            table.HasCheckConstraint("CK_AuditEntry_ModuleCode", Checks.ModuleCode("ModuleCode"));
            table.HasCheckConstraint("CK_AuditEntry_Action", Checks.In<AuditAction>("Action"));
            table.HasTrigger("TR_AuditEntry_AppendOnly");
        });
        builder.Property(e => e.ModuleCode).HasMaxLength(3);
        builder.Property(e => e.EntityName).HasMaxLength(128);
        builder.Property(e => e.EntityKey).HasMaxLength(50);
        builder.Property(e => e.Summary).HasMaxLength(500);
        builder.Property(e => e.SourceAddress).HasMaxLength(45);

        builder.HasIndex(e => e.OccurredAt);
        builder.HasIndex(e => new { e.UserAccountId, e.OccurredAt });
        builder.HasIndex(e => new { e.ModuleCode, e.OccurredAt });
        builder.HasIndex(e => new { e.EntityName, e.EntityKey });
        builder.HasIndex(e => e.ActingAppointmentId).HasFilter("[ActingAppointmentId] IS NOT NULL");

        builder.HasOne(e => e.UserAccount).WithMany().HasForeignKey(e => e.UserAccountId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ActingAppointment).WithMany().HasForeignKey(e => e.ActingAppointmentId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
