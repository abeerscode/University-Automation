using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class VerificationTokenConfiguration : AuditableEntityConfiguration<VerificationToken>
{
    protected override void ConfigureEntity(EntityTypeBuilder<VerificationToken> builder)
    {
        builder.ToTable("VerificationToken", "sec", table =>
        {
            table.HasCheckConstraint("CK_VerificationToken_Purpose", Checks.In<VerificationPurpose>("Purpose"));
            table.HasCheckConstraint("CK_VerificationToken_AttemptCount", "[AttemptCount] BETWEEN 0 AND 5");
            table.HasCheckConstraint("CK_VerificationToken_Issued", Checks.BothOrNeither("TokenHash", "ExpiresAt"));
        });
        builder.Property(e => e.Destination).HasMaxLength(256);
        builder.Property(e => e.TokenHash).HasMaxLength(128);
        builder.Property(e => e.AttemptCount).HasDefaultValue(0);

        builder.HasIndex(e => new { e.UserAccountId, e.Purpose });
        builder.HasIndex(e => e.TokenHash).HasFilter("[TokenHash] IS NOT NULL");
        builder.HasIndex(e => e.CreatedAt);

        builder.HasOne(e => e.UserAccount).WithMany().HasForeignKey(e => e.UserAccountId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
