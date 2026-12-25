namespace UA.Facade.Rules.Academics;

/// <summary>An approved version of a program as BR-05 sees it.</summary>
public sealed record ApprovedCurriculum(int Id, int VersionNo, int EffectiveFromYear);

/// <summary>
/// BR-05: each batch follows one fixed curriculum version, in force at its admission; a new version applies only to batches
/// admitted after it. The version of a batch is the approved one with the latest first admission year on or before the
/// admission year (ACA1).
/// </summary>
public static class CurriculumVersioning
{
    public const string RuleId = "BR-05";

    /// <summary>Whether a draft may be approved for this first admission year. Returns the reason to refuse, or null.</summary>
    /// <param name="effectiveFromYear">The first admission year of the draft.</param>
    /// <param name="approved">The program's versions that are Approved now (not the withdrawn ones).</param>
    /// <param name="batchYears">The admission years of the program's batches already made.</param>
    public static string? FindApprovalProblem(int effectiveFromYear, IEnumerable<ApprovedCurriculum> approved, IEnumerable<int> batchYears)
    {
        if (approved.Where(v => v.EffectiveFromYear >= effectiveFromYear).MaxBy(v => v.EffectiveFromYear) is { } later)
            return $"Version {later.VersionNo} applies from {later.EffectiveFromYear} already, and a new version applies only to batches admitted after it. Change the first admission year to {later.EffectiveFromYear + 1} or later.";
        var lastBatch = batchYears.Where(year => year >= effectiveFromYear).DefaultIfEmpty().Max();
        return lastBatch == 0
            ? null
            : $"The batch of {lastBatch} has been made already and keeps the version it was admitted under. Change the first admission year to {lastBatch + 1} or later.";
    }

    /// <summary>The version that a batch admitted in this year follows; null when none is approved for it.</summary>
    public static ApprovedCurriculum? InForce(IEnumerable<ApprovedCurriculum> approved, int admissionYear) =>
        approved.Where(v => v.EffectiveFromYear <= admissionYear).MaxBy(v => v.EffectiveFromYear);

    /// <summary>The version an approved draft replaces: the approved one with the latest first admission year.</summary>
    public static int? Supersedes(IEnumerable<ApprovedCurriculum> approved) => approved.MaxBy(v => v.EffectiveFromYear)?.Id;

    /// <summary>An approved version stays in force for the batches that follow it. Returns the reason to refuse, or null.</summary>
    public static string? FindWithdrawalProblem(bool aBatchFollowsIt) =>
        aBatchFollowsIt
            ? "Batches follow this version, so it stays in force for them. A version can be withdrawn only while no batch follows it."
            : null;
}
