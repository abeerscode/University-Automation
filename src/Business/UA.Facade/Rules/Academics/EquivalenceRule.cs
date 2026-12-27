namespace UA.Facade.Rules.Academics;

/// <summary>A course of a curriculum version as the equivalence rules see it.</summary>
/// <param name="LineId">The course in that version.</param>
/// <param name="CourseId">The department's course, the same in every version that has its code.</param>
public sealed record VersionCourse(int LineId, int CourseId, string Code);

/// <summary>
/// FR-ACA-04: an equivalence table maps each course of an older curriculum version to a course of a newer version of the same
/// program, or says that it has no equivalent and is examined in its old form (FR-EXM-21).
/// </summary>
public static class EquivalenceRule
{
    public const string RuleId = "FR-ACA-04";

    /// <summary>
    /// Whether two versions can have a table. The first admission year says which one is older: an old curriculum that is
    /// imported late has a higher number than a newer one (FR-SEC-14). Returns the reason to refuse, or null.
    /// </summary>
    public static string? FindPairProblem(int oldProgramId, int oldFromYear, bool oldIsApproved, int newProgramId, int newFromYear, bool newIsApproved)
    {
        if (oldProgramId != newProgramId)
            return "The two curriculum versions belong to different programs. Choose two versions of the same program.";
        if (oldFromYear >= newFromYear)
            return "A table leads from an older version to a newer one. Choose the older version first.";
        return oldIsApproved && newIsApproved
            ? null
            : "Both curriculum versions must be approved, because only an approved version has fixed courses. Have the version approved first.";
    }

    /// <summary>The proposal for a first table: every old course whose code is also in the new version.</summary>
    /// <returns>The new course for each old one that has a proposal.</returns>
    public static IReadOnlyDictionary<int, int> Propose(IEnumerable<VersionCourse> oldCourses, IEnumerable<VersionCourse> newCourses)
    {
        var byCourse = newCourses.ToDictionary(c => c.CourseId, c => c.LineId);
        return oldCourses.Where(c => byCourse.ContainsKey(c.CourseId)).ToDictionary(c => c.LineId, c => byCourse[c.CourseId]);
    }

    /// <summary>
    /// A table is complete when every course of the old version has a line, so that "no equivalent" is a decision and never an
    /// omission. Returns the reason to refuse the approval, or null.
    /// </summary>
    public static string? FindOpenProblem(IEnumerable<VersionCourse> oldCourses, IReadOnlySet<int> decidedLineIds)
    {
        var open = oldCourses.Where(c => !decidedLineIds.Contains(c.LineId)).Select(c => c.Code).ToList();
        return open.Count == 0
            ? null
            : $"Not decided yet: {string.Join(", ", open)}. Choose the equivalent course of each, or \"No equivalent\".";
    }
}
