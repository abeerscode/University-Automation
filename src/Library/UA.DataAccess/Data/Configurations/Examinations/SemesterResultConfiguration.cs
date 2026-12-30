using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class SemesterResultConfiguration : AuditableEntityConfiguration<SemesterResult>
{
    protected override void ConfigureEntity(EntityTypeBuilder<SemesterResult> builder)
    {
        builder.ToTable("SemesterResult", "exm", table =>
        {
            table.HasCheckConstraint("CK_SemesterResult_Status", Checks.In<SemesterResultStatus>("Status"));
            table.HasCheckConstraint("CK_SemesterResult_Cause", Checks.In<SemesterResultCause>("Cause"));
            table.HasCheckConstraint("CK_SemesterResult_Semester",
                "([YearNo] IS NULL AND [SemesterNo] IS NULL) OR ([YearNo] IS NOT NULL AND [SemesterNo] IS NOT NULL AND [YearNo] BETWEEN 1 AND 4 AND [SemesterNo] IN (1, 2))");
            table.HasCheckConstraint("CK_SemesterResult_Points",
                "([Gpa] IS NULL OR [Gpa] BETWEEN 0 AND 4) AND ([Cgpa] IS NULL OR [Cgpa] BETWEEN 0 AND 4) AND ([Status] <> N'Pending' OR ([Gpa] IS NULL AND [Cgpa] IS NULL)) AND ([Status] <> N'Published' OR [Cgpa] IS NOT NULL) AND ([Gpa] IS NULL OR [YearNo] IS NOT NULL)");
            table.HasCheckConstraint("CK_SemesterResult_Cancelled",
                "([Status] = N'Cancelled' AND [Cause] = N'Readmission') OR ([Status] <> N'Cancelled' AND [Cause] <> N'Readmission')");
            table.HasCheckConstraint("CK_SemesterResult_Credits", "[CreditsEarned] >= 0 AND [CreditsEarned] <= [CreditsCounted]");
            table.HasCheckConstraint("CK_SemesterResult_Version",
                "([VersionNo] = 1 AND [SupersedesId] IS NULL) OR ([VersionNo] > 1 AND [SupersedesId] IS NOT NULL AND [Reason] IS NOT NULL)");
            table.HasCheckConstraint("CK_SemesterResult_Source", "[ImportBatchId] IS NOT NULL OR [ResultSheetId] IS NOT NULL");
        });
        builder.Property(e => e.StudentId).HasColumnType("char(8)");
        builder.Property(e => e.Gpa).HasPrecision(3, 2);
        builder.Property(e => e.Cgpa).HasPrecision(3, 2);
        builder.Property(e => e.CreditsCounted).HasPrecision(5, 1);
        builder.Property(e => e.CreditsEarned).HasPrecision(5, 1);
        builder.Property(e => e.IsCurrent).HasDefaultValue(true);
        builder.Property(e => e.Reason).HasMaxLength(500);

        builder.HasIndex(e => new { e.StudentId, e.AcademicTermId, e.IsSpecial }, "UX_SemesterResult_Current").IsUnique()
            .HasFilter("[IsCurrent] = 1");
        builder.HasIndex(e => new { e.StudentId, e.AcademicTermId, e.IsSpecial, e.VersionNo }, "UX_SemesterResult_Version").IsUnique();
        builder.HasIndex(e => e.SupersedesId).IsUnique()
            .HasFilter("[SupersedesId] IS NOT NULL");
        builder.HasIndex(e => e.ResultSheetId);
        builder.HasIndex(e => new { e.AcademicTermId, e.YearNo, e.SemesterNo });
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.ImportBatchId);

        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ResultSheet).WithMany().HasForeignKey(e => e.ResultSheetId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.AcademicTerm).WithMany().HasForeignKey(e => e.AcademicTermId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Supersedes).WithMany().HasForeignKey(e => e.SupersedesId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ImportBatch).WithMany().HasForeignKey(e => e.ImportBatchId).OnDelete(DeleteBehavior.NoAction);
    }
}
