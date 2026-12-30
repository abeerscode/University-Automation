using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;

namespace UA.DataAccess.Data.Configurations.Finance;

internal sealed class DueConfiguration : AuditableEntityConfiguration<Due>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Due> builder)
    {
        builder.ToTable("Due", "fin", table =>
        {
            table.HasCheckConstraint("CK_Due_Status", Checks.In<DueStatus>("Status"));
            table.HasCheckConstraint("CK_Due_Amount", "[Amount] > 0");
            table.HasCheckConstraint("CK_Due_Cancelled",
                "([Status] = N'Cancelled' AND [CancelledAt] IS NOT NULL AND [CancellationReason] IS NOT NULL) OR ([Status] <> N'Cancelled' AND [CancelledAt] IS NULL AND [CancellationReason] IS NULL)");
        });
        builder.Property(e => e.Description).HasMaxLength(200);
        builder.Property(e => e.Amount).HasPrecision(18, 2);
        builder.Property(e => e.CancellationReason).HasMaxLength(500);

        builder.HasAlternateKey(e => new { e.Id, e.LedgerAccountId }).HasName("UX_Due_Id_LedgerAccountId");
        builder.HasIndex(e => new { e.LedgerAccountId, e.Status, e.DueDate });
        builder.HasIndex(e => new { e.Status, e.DueDate });
        builder.HasIndex(e => e.FeeTypeId);
        builder.HasIndex(e => e.AcademicTermId);
        builder.HasIndex(e => e.LedgerAccountId, "UX_Due_OpeningBalance").IsUnique()
            .HasFilter("[ImportBatchId] IS NOT NULL AND [Status] <> N'Cancelled'");
        builder.HasIndex(e => e.ImportBatchId);

        builder.HasOne(e => e.LedgerAccount).WithMany(p => p.Dues).HasForeignKey(e => e.LedgerAccountId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.FeeType).WithMany().HasForeignKey(e => e.FeeTypeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.AcademicTerm).WithMany().HasForeignKey(e => e.AcademicTermId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ImportBatch).WithMany().HasForeignKey(e => e.ImportBatchId).OnDelete(DeleteBehavior.NoAction);
    }
}
