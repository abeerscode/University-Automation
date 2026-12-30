using System.Globalization;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty.Enums;
using UA.Facade.Rules.Administration;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Rules.Faculty;

/// <summary>A part of the work of a shared offering: a mark component, or one half of the semester-final paper (BR-31).</summary>
/// <param name="PaperPart">A or B for the semester final; null for every other component.</param>
public readonly record struct TeachingDuty(MarkComponentType Component, string? PaperPart);

/// <summary>FR-FAC-05, FR-FAC-09 (FAC2): who may teach an offering, and how two or more teachers share it.</summary>
public static class OfferingTeacherRule
{
    public const string RuleId = "FR-FAC-05";
    public const string StatusRuleId = "FR-FAC-09";

    /// <summary>
    /// What two or more teachers divide. Attendance is computed (BR-12). A project, an internship and a viva voce course have
    /// examiners per student or a committee instead (BR-15), so they have nothing to divide.
    /// </summary>
    public static IReadOnlyList<TeachingDuty> Duties(CourseType type, IEnumerable<MarkComponentType> components) =>
        type is not (CourseType.Theory or CourseType.Sessional) ? []
            : [.. components.Where(c => c != MarkComponentType.Attendance).SelectMany(c => c == MarkComponentType.SemesterFinal
                ? new[] { new TeachingDuty(c, "A"), new TeachingDuty(c, "B") }
                : [new TeachingDuty(c, null)])];

    /// <summary>Whether the division is complete and gives every teacher something. Returns the reason to refuse, or null.</summary>
    /// <param name="duties">What has to be divided.</param>
    /// <param name="division">The teacher of each duty.</param>
    /// <param name="teacherIds">The teachers of the offering after the change.</param>
    public static string? FindDivisionProblem(
        IReadOnlyCollection<TeachingDuty> duties, IReadOnlyDictionary<TeachingDuty, int> division, IReadOnlyCollection<int> teacherIds)
    {
        if (duties.Count == 0 || teacherIds.Count < 2)
            return null;
        if (duties.Any(d => !division.ContainsKey(d)))
            return "Not every part of the course has a teacher. Choose one for each part.";
        if (division.Any(d => !duties.Contains(d.Key) || !teacherIds.Contains(d.Value)))
            return "The division names a person or a part that does not belong to this offering. Open the page again and choose from the lists.";
        if (teacherIds.Count > duties.Count)
            return $"This course has only {duties.Count} parts to divide, so it can have at most {duties.Count} teachers.";
        return teacherIds.Any(id => !division.Values.Contains(id))
            ? "One of the teachers has no part of the course. Give every teacher at least one part."
            : null;
    }

    /// <summary>FR-FAC-09: a new assignment needs an Active person whose account lasts until the end of the semester.</summary>
    /// <param name="teacher">With the employee and the account.</param>
    /// <param name="lastDay">The last day of the work: the end of the semester, or today for a mentor.</param>
    /// <param name="today">The date in Dhaka.</param>
    public static string? FindTeacherProblem(FacultyMember teacher, DateOnly lastDay, DateOnly today)
    {
        var name = teacher.Employee.NameEnglish;
        if (!teacher.IsActive || teacher.Employee.Status == EmployeeStatus.Left)
            return $"{name} no longer teaches here. Choose another teacher.";
        if (teacher.Employee.Status == EmployeeStatus.OnLeave)
            return $"{name} is on leave and gets no new assignment. Choose another teacher.";
        UserAccount account = teacher.Employee.UserAccount;
        if (!AccountStanding.IsUsable(account, today))
            return $"The account of {name} is not active. The System Administrator activates it under Users and roles.";
        return account.ExpiresOn < lastDay
            ? $"The account of {name} ends on {account.ExpiresOn!.Value.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}, before the last day of the semester. "
                + "Ask the System Administrator to move the last day of the account first."
            : null;
    }

    /// <summary>
    /// FAC2, open point 5: once the semester is over the teachers stay as they are. Only the Chairman may still replace one, or
    /// assign one where none is left, until the marks are published.
    /// </summary>
    public static string? FindPeriodProblem(DateOnly semesterEnd, DateOnly today, bool isChairman, bool isPublished, bool fillsGap)
    {
        if (today <= semesterEnd)
            return null;
        if (isPublished)
            return "The result of this course is published, so its teachers are part of the academic history.";
        if (!fillsGap)
            return "The semester is over, so its teachers no longer change. A teacher who cannot complete the marks can still be replaced.";
        return isChairman ? null : "The semester is over. Only the Department Chairman can still replace a teacher, so that the marks can be completed.";
    }
}
