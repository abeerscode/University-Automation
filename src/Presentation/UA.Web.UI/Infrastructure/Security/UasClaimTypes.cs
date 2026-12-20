namespace UA.Web.UI.Infrastructure.Security;

/// <summary>Claims beyond the standard name identifier, name and role.</summary>
public static class UasClaimTypes
{
    /// <summary>One claim per role held, valued "role:department ID:acting appointment ID"; the IDs may be empty.</summary>
    public const string HeldRole = "uas:held-role";

    /// <summary>The account's security stamp at sign-in. The session ends when the account has another one.</summary>
    public const string SecurityStamp = "uas:security-stamp";

    /// <summary>Present when the person also gave a code at sign-in (FR-SEC-02).</summary>
    public const string CodeConfirmed = "uas:code-confirmed";
}
