namespace UA.Facade.Rules.Examinations;

/// <summary>A version of a mark scheme, as far as its time matters.</summary>
/// <param name="IsCurrent">False once another version replaced it before it took effect.</param>
public sealed record SchemeVersion(int Id, DateOnly EffectiveFrom, bool IsCurrent);

/// <summary>FR-EXM-11, SR-03: a change of a mark scheme applies from the next semester, never to an earlier one.</summary>
public static class MarkSchemeVersioning
{
    /// <summary>The version in force on the first day of the semester; null when there is none.</summary>
    public static SchemeVersion? InForce(IEnumerable<SchemeVersion> versions, DateOnly semesterStart) =>
        versions.Where(v => v.IsCurrent && v.EffectiveFrom <= semesterStart).MaxBy(v => v.EffectiveFrom);

    /// <summary>A change made today applies from the next semester; the semester that starts today has started.</summary>
    public static DateOnly StartOfChange(DateOnly today) => today.Month < 7 ? new DateOnly(today.Year, 7, 1) : new DateOnly(today.Year + 1, 1, 1);

    /// <summary>
    /// The first version of a new scheme covers the semester that runs now: no course uses the scheme yet, so nothing earlier
    /// changes, and a course of this semester can use it at once.
    /// </summary>
    public static DateOnly StartOfNewScheme(DateOnly today) => new(today.Year, today.Month < 7 ? 1 : 7, 1);
}
