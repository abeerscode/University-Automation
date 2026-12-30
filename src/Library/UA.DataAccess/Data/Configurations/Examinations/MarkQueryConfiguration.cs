using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class MarkQueryConfiguration : AuditableEntityConfiguration<MarkQuery>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MarkQuery> builder)
    {
        builder.ToTable("MarkQuery", "exm", table =>
        {
            table.HasCheckConstraint("CK_MarkQuery_ComponentType", Checks.In<MarkComponentType>("ComponentType"));
            table.HasCheckConstraint("CK_MarkQuery_Answered", Checks.BothOrNeither("Answer", "AnsweredAt"));
        });
        builder.Property(e => e.Question).HasMaxLength(1000);
        builder.Property(e => e.Answer).HasMaxLength(1000);

        builder.HasIndex(e => new { e.ResultSheetId, e.AnsweredAt });
        builder.HasIndex(e => e.ExamDutyId);
        builder.HasIndex(e => e.ExamEntryCourseId);
        builder.HasIndex(e => new { e.AskedUserId, e.AnsweredAt });

        builder.HasOne(e => e.ResultSheet).WithMany(p => p.Queries).HasForeignKey(e => e.ResultSheetId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamDuty).WithMany().HasForeignKey(e => e.ExamDutyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamEntryCourse).WithMany().HasForeignKey(e => e.ExamEntryCourseId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.AskedUser).WithMany().HasForeignKey(e => e.AskedUserId).OnDelete(DeleteBehavior.NoAction);
    }
}
