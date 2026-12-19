namespace UA.Framework.Security;

/// <summary>The signed-in user, for scope checks in the Facade (SR-04) and for the audit trail (FR-SEC-07).</summary>
public interface ICurrentUser
{
    /// <summary>Null for a visitor and for background work.</summary>
    int? UserId { get; }

    bool IsAuthenticated { get; }

    /// <summary>Every role the user holds, the acting role included. Values come from <see cref="Security.Roles"/>.</summary>
    IReadOnlyCollection<string> Roles { get; }

    /// <summary>The role held through an acting appointment, recorded as "acting for" (FR-SEC-05); otherwise null.</summary>
    string? ActingRole { get; }

    bool IsInRole(string role);

    /// <summary>
    /// The departments in which the user holds the role. Empty means the role carries no department,
    /// never that it covers all of them.
    /// </summary>
    IReadOnlyCollection<int> GetDepartmentIds(string role);
}
