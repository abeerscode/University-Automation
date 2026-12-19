using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class AuditEntryChangeConfiguration : IEntityTypeConfiguration<AuditEntryChange>
{
    public void Configure(EntityTypeBuilder<AuditEntryChange> builder)
    {
        builder.HasKey(e => e.Id);
        builder.ToTable("AuditEntryChange", "sec", table =>
        {
            table.HasTrigger("TR_AuditEntryChange_AppendOnly");
        });
        builder.Property(e => e.FieldName).HasMaxLength(128);

        builder.HasIndex(e => new { e.AuditEntryId, e.FieldName }).IsUnique();

        builder.HasOne(e => e.AuditEntry).WithMany(e => e.Changes).HasForeignKey(e => e.AuditEntryId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
