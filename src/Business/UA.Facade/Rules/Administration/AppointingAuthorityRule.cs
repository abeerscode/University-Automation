using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Framework.Constants;
using UA.Framework.Security;

namespace UA.Facade.Rules.Administration;

/// <summary>
/// SEC1c: which body may order which appointment is a list in the database (Q-12, Q-19, Q-23). A change needs a decision of
/// the Syndicate (Q-20), is entered by a System Administrator (Q-21) and counts once a second one confirms it (Q-22, BR-43).
/// </summary>
public static class AppointingAuthorityRule
{
    public const string RuleId = "BR-41";

    /// <summary>The kind of appointment that an order of this type gives (Q-23): one kind never allows the other.</summary>
    /// <param name="typeCode">ROLE or ACT.</param>
    public static AppointmentKind KindOf(string typeCode) =>
        typeCode == ApprovalTypeCodes.ActingAppointment ? AppointmentKind.Acting : AppointmentKind.Permanent;

    /// <summary>The appointment in words, for example "acting Accountant".</summary>
    public static string Describe(AppointmentKind kind, string roleName) => kind == AppointmentKind.Acting ? $"acting {roleName}" : roleName;

    /// <summary>The body of an order is on the list for this appointment. Returns the reason to refuse, or null.</summary>
    /// <param name="kind">Acting or permanent.</param>
    /// <param name="body">The body or office that gave the order.</param>
    /// <param name="role">The role the order gives.</param>
    /// <param name="inForce">The bodies with an entry in force for this kind and role.</param>
    public static string? FindBodyProblem(AppointmentKind kind, ApprovingBody body, Role role, IReadOnlyCollection<ApprovingBody> inForce)
    {
        if (inForce.Any(allowed => allowed.Code == body.Code))
            return null;

        var who = string.Join(" or ", inForce.Select(allowed => $"the {allowed.Name}").Order());
        return $"The {body.Name} may not order the appointment of {Describe(kind, role.Name)}. "
            + (who.Length == 0 ? "At the moment no body may: the list \"Who may order appointments\" has no entry for it." : $"Only {who} may.");
    }

    /// <summary>
    /// SEC1c, open point 1: everyone who keeps the list is a System Administrator, so nobody may change an entry for that
    /// role here. Returns the reason to refuse, or null.
    /// </summary>
    public static string? FindFixedRoleProblem(Role role) =>
        role.Code == Roles.SystemAdministrator
            ? "Everyone who keeps this list is a System Administrator, so the entries for that role cannot be changed here. They change only with a new version of the system that the product owner approves."
            : null;

    /// <summary>A new entry makes sense for its role and body. Returns the reason to refuse, or null.</summary>
    /// <param name="kind">Acting or permanent.</param>
    /// <param name="role">The role that the body may give an order for.</param>
    /// <param name="body">The body or office that may give the order.</param>
    public static string? FindEntryProblem(AppointmentKind kind, Role role, ApprovingBody body)
    {
        if (FindFixedRoleProblem(role) is { } isFixed)
            return isFixed;
        if (kind == AppointmentKind.Acting && !role.CanBeActing)
            return $"Nobody can be acting {role.Name}. Choose another role.";
        if (kind == AppointmentKind.Permanent && !role.NeedsAuthorization)
            return $"The role {role.Name} is given without an order, so it needs no entry in this list. Choose another role.";
        if (body.OfficeRoleId == role.Id)
            return $"No office orders its own holder: the {body.Name} may not order the appointment of {Describe(kind, role.Name)}. Choose another body.";

        // SEC1c, open point 3: a body of a department orders only for its own department (SEC1a), so it could never use this entry.
        return body.IsDepartmental && role.ScopeType != RoleScopeType.Department
            ? $"The {body.Name} decides only for its own department, but the role {role.Name} is for the whole university. Choose another body."
            : null;
    }

    /// <summary>
    /// Q-22, BR-43: nobody who may gain by a change takes part in it. Returns the reason to refuse, or null.
    /// </summary>
    /// <param name="rolesOfPerson">The codes of the roles the person holds today or from a later day, given or acting.</param>
    /// <param name="role">The role the entry is for.</param>
    /// <param name="officeRole">The role whose holder decides for the body of the entry; null for a council or committee.</param>
    /// <param name="isRequester">True for the person who entered the change, when somebody else confirms it.</param>
    public static string? FindInterestProblem(IReadOnlyCollection<string> rolesOfPerson, Role role, Role? officeRole, bool isRequester = false)
    {
        var held = rolesOfPerson.Contains(role.Code) ? role : officeRole is not null && rolesOfPerson.Contains(officeRole.Code) ? officeRole : null;
        if (held is null)
            return null;
        return isRequester
            ? $"The person who entered this change now has the role {held.Name}, which the change is about. Reject it; another System Administrator can enter it again."
            : $"You have the role {held.Name}, today or from a later day, and this change is about that role. Another System Administrator must do this.";
    }

    /// <summary>
    /// Q-22, BR-43: it is known who recorded the Syndicate's decision, and that person does not decide on the change.
    /// Returns the reason to refuse, or null.
    /// </summary>
    /// <param name="recordedBy">The user who recorded the decision; null when unknown.</param>
    /// <param name="deciderId">The second person; null while the change is only entered.</param>
    public static string? FindRecorderProblem(int? recordedBy, int? deciderId)
    {
        if (recordedBy is null)
            return "Nobody is known to have recorded this decision, so it does not count here. Ask a person who records approvals to correct the record.";
        return recordedBy == deciderId
            ? "You recorded the Syndicate's decision yourself. Another System Administrator must compare the change with the paper and decide."
            : null;
    }

    /// <summary>
    /// SEC1c, open point 8: somebody can always order the holder of an office. Returns the reason to refuse, or null.
    /// </summary>
    /// <param name="kind">Acting or permanent.</param>
    /// <param name="role">The role of the entry that ends.</param>
    /// <param name="othersInForce">How many other entries are in force for this kind and role.</param>
    public static string? FindLastEntryProblem(AppointmentKind kind, Role role, int othersInForce) =>
        othersInForce == 0
            ? $"This is the last body that may order the appointment of {Describe(kind, role.Name)}. Add another body first, then end this entry."
            : null;
}
