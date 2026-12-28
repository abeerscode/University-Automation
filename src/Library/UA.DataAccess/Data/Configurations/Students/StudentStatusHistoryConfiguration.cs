using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Students;
using UA.Entities.Students.Enums;

namespace UA.DataAccess.Data.Configurations.Students;

internal sealed class StudentStatusHistoryConfiguration : AuditableEntityConfiguration<StudentStatusHistory>
{
    protected override void ConfigureEntity(EntityTypeBuilder<StudentStatusHistory> builder)
    {
        builder.ToTable("StudentStatusHistory", "stu", table =>
        {
            table.HasCheckConstraint("CK_StudentStatusHistory_OldStatus", Checks.In<StudentStatus>("OldStatus"));
            table.HasCheckConstraint("CK_StudentStatusHistory_NewStatus", Checks.In<StudentStatus>("NewStatus"));
            table.HasCheckConstraint("CK_StudentStatusHistory_Change", "[OldStatus] IS NULL OR [OldStatus] <> [NewStatus]");
            table.HasCheckConstraint("CK_StudentStatusHistory_Reason",
                "[Reason] IS NOT NULL OR ([OldStatus] IS NULL AND [CorrectsId] IS NULL)");
            table.HasCheckConstraint("CK_StudentStatusHistory_Approval",
                "[ApprovalRecordId] IS NOT NULL OR ([OldStatus] IS NULL AND [NewStatus] = N'Active' AND [CorrectsId] IS NULL)");
            table.HasCheckConstraint("CK_StudentStatusHistory_SuspendedUntil",
                "([NewStatus] = N'Suspended' AND [SuspendedUntil] IS NOT NULL AND [SuspendedUntil] > [EffectiveDate]) OR "
                + "([NewStatus] <> N'Suspended' AND [SuspendedUntil] IS NULL)");
            table.HasCheckConstraint("CK_StudentStatusHistory_Return",
                "([NewStatus] IN (N'AwaitingReadmission', N'Suspended') AND [ReturnYear] IS NOT NULL AND [ReturnSemester] IS NOT NULL AND "
                + "[ReturnYear] BETWEEN 2000 AND 2100 AND [ReturnSemester] IN (1, 2)) OR "
                + "([NewStatus] NOT IN (N'AwaitingReadmission', N'Suspended') AND [ReturnYear] IS NULL AND [ReturnSemester] IS NULL)");
            table.HasCheckConstraint("CK_StudentStatusHistory_Link",
                "([CorrectsId] IS NULL OR [ReversesId] IS NULL) AND ([ReversesId] IS NULL OR [OldStatus] IS NOT NULL)");
        });
        builder.Property(e => e.Reason).HasMaxLength(500);

        builder.HasIndex(e => new { e.StudentId, e.EffectiveDate });
        builder.HasIndex(e => new { e.NewStatus, e.EffectiveDate });
        builder.HasIndex(e => e.ApprovalRecordId);
        builder.HasIndex(e => e.StudentId, "UX_StudentStatusHistory_First").IsUnique()
            .HasFilter("[OldStatus] IS NULL AND [CorrectsId] IS NULL");
        builder.HasIndex(e => e.CorrectsId).IsUnique().HasFilter("[CorrectsId] IS NOT NULL");
        builder.HasIndex(e => e.ReversesId).IsUnique().HasFilter("[ReversesId] IS NOT NULL");

        builder.HasOne(e => e.Student).WithMany(e => e.StatusHistory).HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Corrects).WithMany().HasForeignKey(e => e.CorrectsId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Reverses).WithMany().HasForeignKey(e => e.ReversesId).OnDelete(DeleteBehavior.NoAction);
    }
}
