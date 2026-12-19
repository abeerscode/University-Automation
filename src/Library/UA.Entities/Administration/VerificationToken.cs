using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>Password reset links and one-time codes. (FR-SEC-01, FR-SEC-02, FR-ADM-02, NFR-INT-10)</summary>
public class VerificationToken : AuditableEntity, ITemporaryRecord
{
    public int UserAccountId { get; set; }

    public UserAccount UserAccount { get; set; } = null!;

    public VerificationPurpose Purpose { get; set; }

    public string Destination { get; set; } = "";

    public string? TokenHash { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public int AttemptCount { get; set; }

    public DateTimeOffset? UsedAt { get; set; }
}
