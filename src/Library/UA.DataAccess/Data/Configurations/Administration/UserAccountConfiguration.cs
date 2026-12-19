using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class UserAccountConfiguration : AuditableEntityConfiguration<UserAccount>
{
    protected override void ConfigureEntity(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("UserAccount", "sec", table =>
        {
            table.HasCheckConstraint("CK_UserAccount_Status", Checks.In<UserAccountStatus>("Status"));
            table.HasCheckConstraint("CK_UserAccount_FailedSignInCount", "[FailedSignInCount] >= 0");
            table.HasCheckConstraint("CK_UserAccount_Contact",
                "([EmailVerifiedAt] IS NULL OR [Email] IS NOT NULL) AND ([MobileVerifiedAt] IS NULL OR [MobileNumber] IS NOT NULL)");
        });
        builder.Property(e => e.UserName).HasMaxLength(256);
        builder.Property(e => e.DisplayName).HasMaxLength(200);
        builder.Property(e => e.PasswordHash).HasMaxLength(200);
        builder.Property(e => e.Email).HasMaxLength(256);
        builder.Property(e => e.MobileNumber).HasMaxLength(20);
        builder.Property(e => e.FailedSignInCount).HasDefaultValue(0);

        builder.HasIndex(e => e.UserName).IsUnique();
        builder.HasIndex(e => e.DisplayName);
        builder.HasIndex(e => e.Email);
        builder.HasIndex(e => e.MobileNumber);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.ExpiresOn).HasFilter("[ExpiresOn] IS NOT NULL");
    }
}
