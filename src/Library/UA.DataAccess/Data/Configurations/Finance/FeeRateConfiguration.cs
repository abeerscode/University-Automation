using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Academics.Enums;
using UA.Entities.Finance;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class FeeRateConfiguration : AuditableEntityConfiguration<FeeRate>
{
    protected override void ConfigureEntity(EntityTypeBuilder<FeeRate> builder)
    {
        builder.ToTable("FeeRate", "fin", table =>
        {
            table.HasCheckConstraint("CK_FeeRate_CourseType", Checks.In<CourseType>("CourseType"));
            table.HasCheckConstraint("CK_FeeRate_Amount", "[Amount] >= 0");
            table.HasCheckConstraint("CK_FeeRate_EffectiveFrom", "DAY([EffectiveFrom]) = 1 AND MONTH([EffectiveFrom]) IN (1, 7)");
            table.HasCheckConstraint("CK_FeeRate_FromAdmissionYear", "[FromAdmissionYear] BETWEEN 2000 AND 2100");
            table.HasCheckConstraint("CK_FeeRate_Approval", "[IsProvisional] = 1 OR [ApprovalRecordId] IS NOT NULL");
            table.HasCheckConstraint("CK_FeeRate_VersionNo", "[VersionNo] >= 1");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Amount).HasPrecision(18, 2);
        builder.Property(e => e.IsCurrent).HasDefaultValue(true);

        builder.HasIndex(e => new { e.FeeTypeId, e.DepartmentId, e.CourseType, e.FromAdmissionYear, e.EffectiveFrom }, "UX_FeeRate_Current").IsUnique()
            .HasFilter("[IsCurrent] = 1");
        builder.HasIndex(e => e.SupersedesId).IsUnique()
            .HasFilter("[SupersedesId] IS NOT NULL");
        builder.HasIndex(e => e.FeeTypeId);
        builder.HasIndex(e => e.DepartmentId);
        builder.HasIndex(e => e.ApprovalRecordId);

        builder.HasOne(e => e.FeeType).WithMany(p => p.Rates).HasForeignKey(e => e.FeeTypeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Supersedes).WithMany().HasForeignKey(e => e.SupersedesId).OnDelete(DeleteBehavior.NoAction);

        builder.HasData(FinanceSeed.FeeRates);
    }
}
