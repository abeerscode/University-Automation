using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Framework.Constants;
using UA.Framework.Security;

namespace UA.Facade.Rules.Administration;

/// <summary>
/// Q-10, SEC1a: a privileged role and an acting appointment are given only on a written order that names the person, the role
/// and the department, recorded independently of who gives the role (BR-41, BR-43, FR-SEC-04, FR-SEC-05).
/// </summary>
public static class RoleOrder
{
    /// <summary>
    /// SEC1a, open point 4, as approved on 2026-12-21: the Syndicate orders all five privileged roles, the Registrar also the
    /// Accountant, the Department Chairman and the System Administrator. Q-23 asks whether this becomes configurable.
    /// </summary>
    private static readonly Dictionary<string, string[]> Authorities = new()
    {
        [Roles.Registrar] = [ApprovingBodyCodes.Syndicate],
        [Roles.ControllerOfExaminations] = [ApprovingBodyCodes.Syndicate],
        [Roles.Accountant] = [ApprovingBodyCodes.Syndicate, ApprovingBodyCodes.Registrar],
        [Roles.DepartmentChairman] = [ApprovingBodyCodes.Syndicate, ApprovingBodyCodes.Registrar],
        [Roles.SystemAdministrator] = [ApprovingBodyCodes.Syndicate, ApprovingBodyCodes.Registrar]
    };

    /// <summary>True for the types of order whose lines name persons and roles.</summary>
    public static bool HasLines(string typeCode) => typeCode is ApprovalTypeCodes.RoleAssignment or ApprovalTypeCodes.ActingAppointment;

    /// <summary>Returns the reason to refuse, or null: an order of these types names at least one person, other decisions none.</summary>
    /// <param name="typeCode">The type of the decision.</param>
    /// <param name="lineCount">The number of lines.</param>
    public static string? FindCountProblem(string typeCode, int lineCount) =>
        HasLines(typeCode) && lineCount == 0
            ? "An order of this type names who receives which role. Enter at least one line: user name, role and, for a department role, the department."
            : !HasLines(typeCode) && lineCount > 0
                ? "Only an order of the type Role assignment (ROLE) or Acting appointment (ACT) names persons and roles. Clear the lines, or choose one of these types."
                : null;

    /// <summary>One line of an order: person, role and department. Returns the reason to refuse, or null.</summary>
    /// <param name="typeCode">ROLE or ACT.</param>
    /// <param name="body">The body or office that gave the order.</param>
    /// <param name="role">The role the line gives.</param>
    /// <param name="departmentId">The department of the role.</param>
    public static string? FindLineProblem(string typeCode, ApprovingBody body, Role role, int? departmentId)
    {
        if (typeCode == ApprovalTypeCodes.RoleAssignment && !role.NeedsAuthorization)
            return $"The role {role.Name} is given without an order. An order of the type ROLE names only Registrar, Controller of Examinations, Accountant, Department Chairman or System Administrator.";
        if (typeCode == ApprovalTypeCodes.ActingAppointment && !role.CanBeActing)
            return $"Nobody can be acting {role.Name}. Choose Registrar, Controller of Examinations, Department Chairman or Accountant.";
        if (role.ScopeType == RoleScopeType.Department && departmentId is null)
            return $"The role {role.Name} belongs to one department. Choose the department in this line.";
        if (role.ScopeType != RoleScopeType.Department && departmentId is not null)
            return $"The role {role.Name} is not for one department. Leave the department of this line empty.";
        if (typeCode == ApprovalTypeCodes.RoleAssignment && Authorities.TryGetValue(role.Code, out var allowed) && !allowed.Contains(body.Code))
            return $"The {body.Name} does not appoint a {role.Name}. Only {string.Join(" or ", allowed.Select(Name))} does.";
        return null;
    }

    /// <summary>
    /// BR-43, SEC1a open points 2 and 3: the person who recorded the order is known, is not the System Administrator who
    /// gives the role, and receives no role by the order. The only exception is the order for the first Registrar of a new
    /// installation. Returns the reason to refuse, or null.
    /// </summary>
    /// <param name="recordedBy">The user who recorded the order; null when unknown.</param>
    /// <param name="givenBy">The user who gives the role or records the appointment now.</param>
    /// <param name="recipientIds">The persons the order names.</param>
    /// <param name="isFirstRegistrar">The role is Registrar and no account was ever given that role.</param>
    public static string? FindRecorderProblem(int? recordedBy, int? givenBy, IEnumerable<int> recipientIds, bool isFirstRegistrar)
    {
        if (recordedBy is null)
            return "Nobody is known to have recorded this order, so it does not count. Ask another person who records approvals to correct the record.";
        if (recipientIds.Contains(recordedBy.Value))
            return "This order was recorded by a person who receives a role by it. Ask another person who records approvals to correct the record.";
        return recordedBy == givenBy && !isFirstRegistrar
            ? "You recorded this order yourself. Another person must record an order that you then carry out: ask them to correct the record."
            : null;
    }

    /// <summary>
    /// SEC1a open point 5: one line of an order gives one role. The line is free again only when every role given by it was
    /// revoked before its first day or on the day it was entered, which puts right an entry mistake.
    /// </summary>
    /// <param name="uses">The roles given by the line, also through the earlier versions of a corrected order.</param>
    public static bool IsFree(IEnumerable<UserRole> uses) => uses.All(use => use.RevokedAt is { } revokedAt
        && (DateOnly.FromDateTime(revokedAt.DateTime) < use.StartDate
            || DateOnly.FromDateTime(revokedAt.DateTime) == DateOnly.FromDateTime(use.CreatedAt.DateTime)));

    private static string Name(string bodyCode) => bodyCode == ApprovingBodyCodes.Syndicate ? "the Syndicate" : "the Registrar";
}
