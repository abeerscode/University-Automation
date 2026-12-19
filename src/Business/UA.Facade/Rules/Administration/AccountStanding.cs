using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.Facade.Rules.Administration;

/// <summary>Whether an account may be used: it is active and its last day has not passed (FR-SEC-04, FR-FAC-02).</summary>
public static class AccountStanding
{
    public static bool IsUsable(UserAccount account, DateOnly today) =>
        account.Status == UserAccountStatus.Active && !(account.ExpiresOn < today);
}
