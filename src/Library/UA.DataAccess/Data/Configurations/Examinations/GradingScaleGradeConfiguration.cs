using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class GradingScaleGradeConfiguration : AuditableEntityConfiguration<GradingScaleGrade>
{
    protected override void ConfigureEntity(EntityTypeBuilder<GradingScaleGrade> builder)
    {
        builder.ToTable("GradingScaleGrade", "exm", table =>
        {
            table.HasCheckConstraint("CK_GradingScaleGrade_GradePoint", "[GradePoint] BETWEEN 0 AND 4");
            table.HasCheckConstraint("CK_GradingScaleGrade_LowerBound", "[LowerBound] >= 0 AND [LowerBound] < 100");
        });
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.LetterGrade).HasMaxLength(5);
        builder.Property(e => e.GradePoint).HasPrecision(3, 2);
        builder.Property(e => e.LowerBound).HasPrecision(5, 2);

        builder.HasIndex(e => new { e.GradingScaleId, e.LetterGrade }).IsUnique();
        builder.HasIndex(e => new { e.GradingScaleId, e.LowerBound }).IsUnique();

        builder.HasOne(e => e.GradingScale).WithMany(p => p.Grades).HasForeignKey(e => e.GradingScaleId).OnDelete(DeleteBehavior.NoAction);

        builder.HasData(ExaminationsSeed.GradingScaleGrades);
    }
}
