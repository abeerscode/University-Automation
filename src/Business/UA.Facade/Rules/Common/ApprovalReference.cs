using System.Text.RegularExpressions;
using UA.Entities.Administration;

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
    /// Q-11: a decision for one department authorises nothing outside it, so neither an action of another department nor
    /// one for the whole university. Returns the reason to refuse, or null.
    /// </summary>
    /// <param name="recordDepartmentId">The department of the decision; null only for a body of the whole university.</param>
    /// <param name="actionDepartmentId">The department of the action; null when it is for the whole university.</param>
    /// <param name="departmentName">The department of the decision, for the message.</param>
    public static string? FindScopeProblem(int? recordDepartmentId, int? actionDepartmentId, string? departmentName) =>
        recordDepartmentId is null || recordDepartmentId == actionDepartmentId
            ? null
            : $"This decision is only for the department {departmentName}. Use the reference of a decision that covers this action.";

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
