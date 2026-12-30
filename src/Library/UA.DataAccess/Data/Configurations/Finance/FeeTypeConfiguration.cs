using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class FeeTypeConfiguration : AuditableEntityConfiguration<FeeType>
{
    protected override void ConfigureEntity(EntityTypeBuilder<FeeType> builder)
    {
        builder.ToTable("FeeType", "fin", table =>
        {
            table.HasCheckConstraint("CK_FeeType_ChargeUnit", Checks.In<FeeChargeUnit>("ChargeUnit"));
            table.HasCheckConstraint("CK_FeeType_DueDays", "[DueDays] IS NULL OR [DueDays] BETWEEN 0 AND 365");
            table.HasCheckConstraint("CK_FeeType_Lapses", "[LapsesUnpaid] = 0 OR ([ChargeUnit] = N'PerRequest' AND [DueDays] IS NOT NULL)");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Code).HasMaxLength(30);
        builder.Property(e => e.Name).HasMaxLength(100);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.Name).IsUnique();

        builder.HasData(FinanceSeed.FeeTypes);
    }
}
