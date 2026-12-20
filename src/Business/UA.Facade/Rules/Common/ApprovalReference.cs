using System.Text.RegularExpressions;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.Facade.Rules.Common;

/// <summary>BR-41: a paper decision has an approver, a date and a reference number in the format DEPT-TYPE-YYYY-NNNN.</summary>
public static partial class ApprovalReference
{
    /// <summary>Writes the number in one way, so that the same paper is not recorded twice.</summary>
    public static string Normalize(string referenceNo) => referenceNo.Trim().ToUpperInvariant();

    /// <summary>Who decided and when. Returns the reason to refuse, or null.</summary>
    /// <param name="body">The body or office that decided.</param>
    /// <param name="departmentId">The department of a departmental body.</param>
    /// <param name="decisionDate">The date on the paper.</param>
    /// <param name="today">A decision cannot be recorded before it is taken.</param>
    public static string? FindProblem(ApprovingBody body, int? departmentId, DateOnly decisionDate, DateOnly today)
    {
        if (body.IsDepartmental && departmentId is null)
            return $"Each department has its own {body.Name}. Choose the department.";
        if (!body.IsDepartmental && departmentId is not null)
            return $"The {body.Name} decides for the whole university. Leave the department empty.";
        return decisionDate > today ? "The date of the decision is in the future. Enter the date on the paper." : null;
    }

    /// <summary>
    /// Q-11, SEC1a: for whom a new decision counts. A departmental body always decides for its own department; a body of the
    /// whole university chooses the whole university or names the departments. Returns the reason to refuse, or null.
    /// </summary>
    /// <param name="body">The body or office that decided.</param>
    /// <param name="scope">The scope chosen; for a departmental body it is always <see cref="ApprovalScope.OwnDepartment"/>.</param>
    /// <param name="departmentIds">The departments named, for <see cref="ApprovalScope.SelectedDepartments"/>.</param>
    public static string? FindScopeProblem(ApprovingBody body, ApprovalScope? scope, IReadOnlyCollection<int> departmentIds)
    {
        if (body.IsDepartmental)
            return departmentIds.Count > 0 ? $"The {body.Name} decides only for its own department. Do not name other departments." : null;
        return scope switch
        {
            ApprovalScope.University when departmentIds.Count > 0 =>
                "A decision for the whole university names no departments. Clear them, or choose \"Only the departments named\".",
            ApprovalScope.University => null,
            ApprovalScope.SelectedDepartments when departmentIds.Count == 0 =>
                "Name at least one department that the decision is for, or choose \"The whole university\".",
            ApprovalScope.SelectedDepartments => null,
            _ => $"Choose for whom the decision of the {body.Name} counts: the whole university, or only the departments it names."
        };
    }

    /// <summary>
    /// Q-11: a decision authorises only what its scope covers. A decision for one department or for named departments
    /// authorises nothing outside them, and nothing for the whole university. A record made before SEC1a counts only in its
    /// department; without one it authorises nothing new. Returns the reason to refuse, or null.
    /// </summary>
    /// <param name="scope">The scope of the decision; null in records made before SEC1a.</param>
    /// <param name="recordDepartmentId">The department of a departmental body.</param>
    /// <param name="departmentIds">The departments named, for <see cref="ApprovalScope.SelectedDepartments"/>.</param>
    /// <param name="actionDepartmentId">The department of the action; null when it is for the whole university.</param>
    /// <param name="departmentNames">The departments of the decision, for the message.</param>
    public static string? FindCoverProblem(
        ApprovalScope? scope, int? recordDepartmentId, IReadOnlyCollection<int> departmentIds, int? actionDepartmentId, string? departmentNames)
    {
        switch (scope)
        {
            case ApprovalScope.University:
                return null;
            case ApprovalScope.SelectedDepartments when actionDepartmentId is null:
                return $"This decision is only for {departmentNames}, not for the whole university. Use the reference of a decision for the whole university.";
            case ApprovalScope.SelectedDepartments:
                return departmentIds.Contains(actionDepartmentId.Value)
                    ? null
                    : $"This decision is only for {departmentNames}. Use the reference of a decision that covers this department, or correct the record if it names too few.";
            case null when recordDepartmentId is null:
                return "This record was made before the system asked for whom a decision counts, so it authorises nothing new. Correct the record and choose its scope.";
            default:
                return recordDepartmentId == actionDepartmentId
                    ? null
                    : $"This decision is only for the department {departmentNames}. Use the reference of a decision that covers this action.";
        }
    }

    /// <summary>The reference number. Returns the reason to refuse, or null.</summary>
    /// <param name="referenceNo">The normalized number.</param>
    /// <param name="deptCode">The code of the department, or of the body when the decision is not a department's.</param>
    /// <param name="typeCode">The code of the approval type.</param>
    public static string? FindProblem(string referenceNo, string deptCode, string typeCode)
    {
        var match = Format().Match(referenceNo);
        if (!match.Success)
            return $"The reference number {referenceNo} does not have the format DEPT-TYPE-YYYY-NNNN, for example {deptCode}-{typeCode}-2027-0001. Copy it from the paper.";
        if (match.Groups["dept"].Value != deptCode)
            return $"The reference number starts with {match.Groups["dept"].Value}, but the decision you entered belongs to {deptCode}. Correct the number, the approver or the department.";
        if (match.Groups["type"].Value != typeCode)
            return $"The reference number has the type {match.Groups["type"].Value}, but you chose the type {typeCode}. Correct one of them.";
        return null;
    }

    [GeneratedRegex("^(?<dept>[A-Z0-9]+)-(?<type>[A-Z0-9]+)-[0-9]{4}-[0-9]{4}\\z")]
    private static partial Regex Format();
}
