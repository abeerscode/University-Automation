using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class ExamEntryFormConfiguration : AuditableEntityConfiguration<ExamEntryForm>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamEntryForm> builder)
    {
        builder.ToTable("ExamEntryForm", "exm", table =>
        {
            table.HasCheckConstraint("CK_ExamEntryForm_LateFine", "[LateFineDueId] IS NULL OR [IsLate] = 1");
            table.HasCheckConstraint("CK_ExamEntryForm_Cancelled", Checks.BothOrNeither("CancelledAt", "CancellationReason"));
        });
        builder.Property(e => e.StudentId).HasColumnType("char(8)");
        builder.Property(e => e.CancellationReason).HasMaxLength(500);

        builder.HasAlternateKey(e => new { e.Id, e.ExamEventId }).HasName("UX_ExamEntryForm_Id_ExamEventId");
        builder.HasIndex(e => new { e.ExamEventId, e.StudentId }).IsUnique()
            .HasFilter("[CancelledAt] IS NULL");
        builder.HasIndex(e => e.ExamEventId);
        builder.HasIndex(e => e.StudentId);
        builder.HasIndex(e => e.ExamFeeDueId);
        builder.HasIndex(e => e.LateFineDueId);

        builder.HasOne(e => e.ExamEvent).WithMany().HasForeignKey(e => e.ExamEventId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ExamFeeDue).WithMany().HasForeignKey(e => e.ExamFeeDueId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.LateFineDue).WithMany().HasForeignKey(e => e.LateFineDueId).OnDelete(DeleteBehavior.NoAction);
    }
}
