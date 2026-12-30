using UA.Entities.Examinations.Enums;

namespace UA.Facade.Rules.Examinations;

/// <summary>What Section 13 allows (BR-19 to BR-21).</summary>
/// <param name="ImprovementGrade">The best grade that may be improved.</param>
public sealed record AttemptLimits(int RetakeAttempts, string ImprovementGrade, decimal ImprovementCredits, decimal SpecialExamCredits);

/// <summary>The counted result of a student in a course, with all attempts after the first one.</summary>
/// <param name="Letter">Null while the result is withheld or incomplete.</param>
/// <param name="Attempts">Every attempt with a result, and every entry whose result is not published yet.</param>
/// <param name="IsOpen">An attempt waits for its result.</param>
public sealed record CourseAttempts(int ResultId, int CurriculumCourseId, decimal Credits, string? Letter, IReadOnlyList<ExamEntryType> Attempts, bool IsOpen)
{
    /// <summary>A special examination counts as a retake (BR-21).</summary>
    public int RetakesUsed => Attempts.Count(a => a is ExamEntryType.Retake or ExamEntryType.Special);

    public bool IsFailed => Letter == GradingScaleRule.Fail;
}

/// <summary>BR-19, BR-20, BR-21, FR-EXM-19: which earlier courses a student may sit again. Attempts and credits are counted, never stored.</summary>
public static class AttemptRule
{
    public const string RetakeRuleId = "BR-19";
    public const string ImprovementRuleId = "BR-20";

    /// <summary>The backlog: the courses with F.</summary>
    public static IReadOnlyList<CourseAttempts> Backlog(IEnumerable<CourseAttempts> courses) => [.. courses.Where(c => c.IsFailed)];

    /// <summary>The credits of the courses that the student has improved or entered for.</summary>
    public static decimal ImprovementCreditsUsed(IEnumerable<CourseAttempts> courses) =>
        courses.Where(c => c.Attempts.Contains(ExamEntryType.Improvement)).Sum(c => c.Credits);

    /// <summary>What may be offered for a course in this kind of examination, or null.</summary>
    /// <param name="all">All courses of the student, for the two credit limits.</param>
    public static ExamEntryType? FindOffer(CourseAttempts course, IReadOnlyCollection<CourseAttempts> all, ExamEventType examination, AttemptLimits limits)
    {
        if (course.IsOpen || course.Letter is null)
            return null;
        if (course.IsFailed)
        {
            if (course.RetakesUsed >= limits.RetakeAttempts)
                return null;
            return examination == ExamEventType.SemesterFinal ? ExamEntryType.Retake
                : Backlog(all).Sum(c => c.Credits) <= limits.SpecialExamCredits ? ExamEntryType.Special : null;
        }

        return examination == ExamEventType.SemesterFinal && MayImprove(course.Letter, limits.ImprovementGrade) && !course.Attempts.Contains(ExamEntryType.Improvement)
            && ImprovementCreditsUsed(all) + course.Credits <= limits.ImprovementCredits ? ExamEntryType.Improvement : null;
    }

    /// <summary>The improvements chosen together must stay inside the limit, not only each one.</summary>
    public static string? FindCreditProblem(decimal used, decimal chosen, decimal limit) => used + chosen <= limit ? null
        : FormattableString.Invariant($"Improvement is limited to {limit:0.##} credits in the whole program. You have used {used:0.##} and chose {chosen:0.##}. Choose fewer courses.");

    private static bool MayImprove(string letter, string limit)
    {
        var letters = GradingScaleRule.Letters.ToList();
        return letters.IndexOf(letter) >= letters.IndexOf(limit);
    }
}
