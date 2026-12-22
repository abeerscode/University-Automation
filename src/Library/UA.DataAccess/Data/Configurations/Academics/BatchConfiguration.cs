using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class BatchConfiguration : AuditableEntityConfiguration<Batch>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Batch> builder)
    {
        builder.ToTable("Batch", "aca", table =>
        {
            // The student ID holds 2 digits of the year, and the roll 3 digits (BR-04).
            table.HasCheckConstraint("CK_Batch_AdmissionYear", "[AdmissionYear] BETWEEN 2000 AND 2099");
            table.HasCheckConstraint("CK_Batch_IntakeNo", "[IntakeNo] BETWEEN 1 AND 9");
            table.HasCheckConstraint("CK_Batch_Seats", "[Seats] BETWEEN 1 AND 999");
        });
        builder.Property(e => e.IntakeNo).HasDefaultValue((byte)1);

        builder.HasIndex(e => new { e.ProgramId, e.AdmissionYear, e.IntakeNo }).IsUnique();
        builder.HasIndex(e => e.AdmissionYear);
        builder.HasIndex(e => new { e.CurriculumVersionId, e.ProgramId });
        builder.HasIndex(e => e.ImportBatchId);

        builder.HasOne(e => e.Program).WithMany().HasForeignKey(e => e.ProgramId).OnDelete(DeleteBehavior.NoAction);
        // Composite key: a batch can follow only a curriculum of its own program.
        builder.HasOne(e => e.CurriculumVersion).WithMany().HasForeignKey(e => new { e.CurriculumVersionId, e.ProgramId })
            .HasPrincipalKey(v => new { v.Id, v.ProgramId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ImportBatch).WithMany().HasForeignKey(e => e.ImportBatchId).OnDelete(DeleteBehavior.NoAction);
    }
}
