using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class LedgerAccountConfiguration : AuditableEntityConfiguration<LedgerAccount>
{
    protected override void ConfigureEntity(EntityTypeBuilder<LedgerAccount> builder)
    {
        builder.ToTable("LedgerAccount", "fin", table =>
        {
            table.HasCheckConstraint("CK_LedgerAccount_Owner", "[StudentId] IS NOT NULL");
        });
        builder.Property(e => e.StudentId).HasColumnType("char(8)");

        builder.HasIndex(e => e.StudentId).IsUnique()
            .HasFilter("[StudentId] IS NOT NULL");

        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
    }
}
