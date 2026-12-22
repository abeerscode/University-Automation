using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;

namespace UA.DataAccess.Data.Configurations.Faculty;

internal sealed class EmployeeStatusHistoryConfiguration : AuditableEntityConfiguration<EmployeeStatusHistory>
{
    protected override void ConfigureEntity(EntityTypeBuilder<EmployeeStatusHistory> builder)
    {
        builder.ToTable("EmployeeStatusHistory", "fac", table =>
        {
            table.HasCheckConstraint("CK_EmployeeStatusHistory_OldStatus", Checks.In<EmployeeStatus>("OldStatus"));
            table.HasCheckConstraint("CK_EmployeeStatusHistory_NewStatus", Checks.In<EmployeeStatus>("NewStatus"));
            table.HasCheckConstraint("CK_EmployeeStatusHistory_Change", "[OldStatus] IS NULL OR [OldStatus] <> [NewStatus]");
        });
        builder.Property(e => e.Reason).HasMaxLength(500);

        builder.HasIndex(e => new { e.EmployeeId, e.EffectiveDate });
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.EmployeeId, "UX_EmployeeStatusHistory_First").IsUnique()
            .HasFilter("[OldStatus] IS NULL AND [CorrectsId] IS NULL");
        builder.HasIndex(e => e.CorrectsId).IsUnique().HasFilter("[CorrectsId] IS NOT NULL");

        builder.HasOne(e => e.Employee).WithMany(e => e.StatusHistory).HasForeignKey(e => e.EmployeeId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Corrects).WithMany().HasForeignKey(e => e.CorrectsId).OnDelete(DeleteBehavior.NoAction);
    }
}
