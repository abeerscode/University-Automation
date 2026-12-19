using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>One sign-in account per person. (FR-SEC-01, FR-SEC-02, FR-SEC-04, FR-FAC-02, FR-ADM-02, NFR-SEC-02)</summary>
public class UserAccount : AuditableEntity
{
    public string UserName { get; set; } = "";

    public string DisplayName { get; set; } = "";

    public string? PasswordHash { get; set; }

    public DateTimeOffset? PasswordChangedAt { get; set; }

    public string? Email { get; set; }

    public DateTimeOffset? EmailVerifiedAt { get; set; }

    public string? MobileNumber { get; set; }

    public DateTimeOffset? MobileVerifiedAt { get; set; }

    public UserAccountStatus Status { get; set; }

    public DateOnly? ExpiresOn { get; set; }

    public int FailedSignInCount { get; set; }

    public DateTimeOffset? LockedUntil { get; set; }

    public DateTimeOffset? LastSignInAt { get; set; }

    public Guid SecurityStamp { get; set; }

    public ICollection<UserRole> Roles { get; } = [];
}
