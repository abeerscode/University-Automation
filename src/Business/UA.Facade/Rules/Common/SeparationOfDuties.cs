namespace UA.Facade.Rules.Common;

/// <summary>
/// BR-43, FR-SEC-06: no user approves their own entry or request. The rules for examiners, who may not tabulate, verify or
/// approve a course they examined, come with the examinations (FR-EXM).
/// </summary>
public static class SeparationOfDuties
{
    public const string RuleId = "BR-43";

    /// <summary>Returns the reason to refuse, or null.</summary>
    /// <param name="approverId">The user who wants to decide.</param>
    /// <param name="enteredBy">The user who made the entry or request; null when the system did.</param>
    public static string? FindApprovalProblem(int? approverId, int? enteredBy) =>
        enteredBy is not null && approverId == enteredBy
            ? "You wrote this yourself, so you cannot decide on it. Ask another person who may approve it."
            : null;

    /// <summary>
    /// Q-10: nobody gives a role to themselves, or makes their own access last longer. Returns the reason to refuse, or null.
    /// </summary>
    /// <param name="userId">The user who acts.</param>
    /// <param name="accountId">The account that gets more access.</param>
    public static string? FindOwnAccessProblem(int? userId, int accountId) =>
        userId == accountId
            ? "This is your own account. Another System Administrator must give you a role or change the last day of your account."
            : null;

    /// <summary>
    /// Q-15: nobody alone allows a new action to a role that they hold, or gives one back. Returns the reason to refuse, or null.
    /// </summary>
    /// <param name="ownRoles">The roles of the user who acts: given or acting, in force today or from a later day.</param>
    /// <param name="role">The code of the role that gets the action.</param>
    public static string? FindOwnPermissionProblem(IEnumerable<string> ownRoles, string role) =>
        ownRoles.Contains(role)
            ? "You hold this role yourself, so you cannot allow it a new action: that would widen your own access. Leave the action as it is."
            : null;

    /// <summary>FAC1, Q-10: nobody changes their own designation, faculty type, post or status. Returns the reason to refuse, or null.</summary>
    /// <param name="userId">The user who acts.</param>
    /// <param name="accountId">The account of the person whose profile changes.</param>
    public static string? FindOwnPostProblem(int? userId, int accountId) =>
        userId == accountId
            ? "This is your own profile. Ask another person who keeps profiles to change your post, designation, type or status."
            : null;
}
