using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class ActingAppointmentConfiguration : AuditableEntityConfiguration<ActingAppointment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ActingAppointment> builder)
    {
        builder.ToTable("ActingAppointment", "sec", table =>
        {
            table.HasCheckConstraint("CK_ActingAppointment_EndDate", "[EndDate] >= [StartDate]");
            table.HasCheckConstraint("CK_ActingAppointment_Revoked",
                Checks.BothOrNeither("RevokedAt", "RevocationReason"));
        });
        builder.Property(e => e.RevocationReason).HasMaxLength(500);

        builder.HasIndex(e => new { e.UserAccountId, e.EndDate });
        builder.HasIndex(e => new { e.RoleId, e.DepartmentId });
        builder.HasIndex(e => e.DepartmentId);
        builder.HasIndex(e => e.StartDate);
        builder.HasIndex(e => e.EndDate);
        builder.HasIndex(e => e.ApprovalRecordId);

        builder.HasOne(e => e.UserAccount).WithMany().HasForeignKey(e => e.UserAccountId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Role).WithMany().HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
