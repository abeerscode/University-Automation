using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExamCommitteeMemberConfiguration : AuditableEntityConfiguration<ExamCommitteeMember>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamCommitteeMember> builder)
    {
        builder.ToTable("ExamCommitteeMember", "exm", table =>
        {
            table.HasCheckConstraint("CK_ExamCommitteeMember_MemberRole", Checks.In<CommitteeRole>("MemberRole"));
            table.HasCheckConstraint("CK_ExamCommitteeMember_Designation", Checks.In<Designation>("Designation"));
            table.HasCheckConstraint("CK_ExamCommitteeMember_EndCause", Checks.In<CommitteeEndCause>("EndCause"));
            table.HasCheckConstraint("CK_ExamCommitteeMember_Person",
                "([FacultyId] IS NOT NULL AND [ExternalExaminerId] IS NULL) OR ([FacultyId] IS NULL AND [ExternalExaminerId] IS NOT NULL AND [MemberRole] = N'External')");
            table.HasCheckConstraint("CK_ExamCommitteeMember_Ended",
                "([EndedAt] IS NULL AND [EndCause] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndCause] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AppointedAt])");
            table.HasCheckConstraint("CK_ExamCommitteeMember_Replaces", "[ReplacesId] IS NULL OR [ApprovalRecordId] IS NOT NULL");
        });
        builder.Property(e => e.Affiliation).HasMaxLength(200);
        builder.Property(e => e.EndReason).HasMaxLength(500);

        builder.HasIndex(e => e.ExamCommitteeId, "UX_ExamCommitteeMember_Chairman").IsUnique()
            .HasFilter("[MemberRole] = N'Chairman' AND [EndedAt] IS NULL");
        builder.HasIndex(e => e.ExamCommitteeId, "UX_ExamCommitteeMember_External").IsUnique()
            .HasFilter("[MemberRole] = N'External' AND [EndedAt] IS NULL");
        builder.HasIndex(e => new { e.ExamCommitteeId, e.FacultyId }, "UX_ExamCommitteeMember_Faculty").IsUnique()
            .HasFilter("[FacultyId] IS NOT NULL AND [EndedAt] IS NULL");
        builder.HasIndex(e => e.ReplacesId).IsUnique()
            .HasFilter("[ReplacesId] IS NOT NULL");
        builder.HasIndex(e => e.ExamCommitteeId, "IX_ExamCommitteeMember_ExamCommitteeId");
        builder.HasIndex(e => new { e.FacultyId, e.EndedAt });
        builder.HasIndex(e => new { e.ExternalExaminerId, e.EndedAt });
        builder.HasIndex(e => e.ApprovalRecordId);

        builder.HasOne(e => e.ExamCommittee).WithMany(p => p.Members).HasForeignKey(e => e.ExamCommitteeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Faculty).WithMany().HasForeignKey(e => e.FacultyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExternalExaminer).WithMany().HasForeignKey(e => e.ExternalExaminerId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Replaces).WithMany().HasForeignKey(e => e.ReplacesId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ApprovalRecord).WithMany().HasForeignKey(e => e.ApprovalRecordId).OnDelete(DeleteBehavior.NoAction);
    }
}
