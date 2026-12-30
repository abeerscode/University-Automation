using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class AdmitCardConfiguration : AuditableEntityConfiguration<AdmitCard>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AdmitCard> builder)
    {
        builder.ToTable("AdmitCard", "exm", table =>
        {
            table.HasCheckConstraint("CK_AdmitCard_Revoked", Checks.BothOrNeither("RevokedAt", "RevocationReason"));
        });
        builder.Property(e => e.CardNo).HasMaxLength(30);
        builder.Property(e => e.RevocationReason).HasMaxLength(500);

        builder.HasIndex(e => e.CardNo).IsUnique();
        builder.HasIndex(e => e.ExamEntryFormId).IsUnique()
            .HasFilter("[RevokedAt] IS NULL");
        builder.HasIndex(e => e.ExamEntryFormId, "IX_AdmitCard_ExamEntryFormId");

        builder.HasOne(e => e.ExamEntryForm).WithMany(p => p.AdmitCards).HasForeignKey(e => e.ExamEntryFormId).OnDelete(DeleteBehavior.NoAction);
    }
}
