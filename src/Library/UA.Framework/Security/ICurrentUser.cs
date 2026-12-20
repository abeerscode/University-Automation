namespace UA.Framework.Security;

/// <summary>The signed-in user, for scope checks in the Facade (SR-04) and for the audit trail (FR-SEC-07).</summary>
public interface ICurrentUser
{
    /// <summary>Null for a visitor and for background work.</summary>
    int? UserId { get; }

    /// <summary>Every role in force, the acting ones included. Empty for a visitor and for background work.</summary>
    IReadOnlyCollection<HeldRole> HeldRoles { get; }

    bool IsAuthenticated => UserId is not null;

    bool IsInRole(string role) => HeldRoles.Any(held => held.Role == role);
}

/// <summary>One role a user holds today.</summary>
/// <param name="Role">A constant of <see cref="Roles"/>.</param>
/// <param name="DepartmentId">Null when the role carries no department, never because it covers all of them.</param>
/// <param name="ActingAppointmentId">Set when the role is held through an acting appointment (FR-SEC-05).</param>
public sealed record HeldRole(string Role, int? DepartmentId = null, int? ActingAppointmentId = null);
