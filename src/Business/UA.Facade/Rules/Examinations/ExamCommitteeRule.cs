using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty.Enums;

namespace UA.Facade.Rules.Examinations;

/// <summary>A person for a seat in an examination committee.</summary>
/// <param name="IsFromDepartment">A teacher of the department that forms the committee.</param>
/// <param name="IsHead">The Chairman of that department today.</param>
public sealed record CommitteeCandidate(string Name, Designation Designation, bool IsFromDepartment, bool IsHead);

/// <summary>BR-30, FR-EXM-02: who may sit in an examination committee, and when a committee is complete.</summary>
public static class ExamCommitteeRule
{
    public const string RuleId = "BR-30";
    public const int InternalMembers = 3;

    /// <param name="role">The seat.</param>
    /// <param name="person">Who should take it.</param>
    /// <param name="allowsLecturers">The approval says that lecturers are needed.</param>
    /// <returns>The reason to refuse, or null.</returns>
    public static string? FindSeatProblem(CommitteeRole role, CommitteeCandidate person, bool allowsLecturers) => role switch
    {
        CommitteeRole.Chairman when !person.IsFromDepartment =>
            $"{person.Name} does not teach in this department. The chairman of a committee is the Chairman or a teacher of the department.",
        CommitteeRole.Chairman when !person.IsHead && person.Designation < Designation.AssociateProfessor =>
            $"{person.Name} cannot chair the committee. The chairman is the Department Chairman or a teacher who is at least an associate professor.",
        CommitteeRole.Internal when !person.IsFromDepartment =>
            $"{person.Name} does not teach in this department, so this person can only be the external member.",
        CommitteeRole.Internal when person.Designation < Designation.AssistantProfessor && !allowsLecturers =>
            $"{person.Name} is a lecturer. An internal member is at least an assistant professor; a lecturer is possible only when the subject of the approval says that lecturers are needed.",
        CommitteeRole.External when person.IsFromDepartment =>
            $"{person.Name} teaches in this department. The external member comes from another department or university.",
        CommitteeRole.External when person.Designation < Designation.AssociateProfessor =>
            $"{person.Name} cannot be the external member, who is at least an associate professor. Choose another person.",
        _ => null
    };

    /// <summary>EXM1: lecturers are accepted only with a note in the approval, so its subject must name them.</summary>
    public static bool AllowsLecturers(string approvalSubject) => approvalSubject.Contains("lecturer", StringComparison.OrdinalIgnoreCase);

    /// <summary>One chairman, three internal members and one external member.</summary>
    public static bool IsComplete(IReadOnlyCollection<CommitteeRole> current) =>
        current.Count(r => r == CommitteeRole.Chairman) == 1 && current.Count(r => r == CommitteeRole.Internal) == InternalMembers && current.Count(r => r == CommitteeRole.External) == 1;
}
