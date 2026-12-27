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
    /// <param name="isImported">
    /// An imported version (FR-SEC-14) was in force before the system, so it may be older than an approved version (ACA1). It
    /// must still come before the batches that it applies to: those admitted before the next approved version.
    /// </param>
    public static string? FindApprovalProblem(
        int effectiveFromYear, IEnumerable<ApprovedCurriculum> approved, IEnumerable<int> batchYears, bool isImported = false)
    {
        if (isImported)
        {
            var next = approved.Where(v => v.EffectiveFromYear >= effectiveFromYear).MinBy(v => v.EffectiveFromYear);
            if (next?.EffectiveFromYear == effectiveFromYear)
                return $"Version {next.VersionNo} applies from {effectiveFromYear} already, and a batch follows one version. Correct the first admission year, or withdraw this draft.";
            var made = batchYears.Where(year => year >= effectiveFromYear && year < (next?.EffectiveFromYear ?? int.MaxValue)).DefaultIfEmpty().Min();
            return made == 0
                ? null
                : $"The batch of {made} has been made already and keeps its version, so a curriculum from {effectiveFromYear} can no longer apply to it. Correct the first admission year, or withdraw this draft.";
        }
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

    /// <summary>
    /// The first admission year of an imported draft that would be in force for this batch once it is approved; null when there is
    /// none. The batch waits for it, because it could not change to it any more (FR-SEC-14).
    /// </summary>
    /// <param name="inForce">The approved version in force now.</param>
    /// <param name="importedDraftYears">The first admission years of the program's imported drafts.</param>
    /// <param name="admissionYear">The admission year of the batch.</param>
    public static int? FindWaitingYear(ApprovedCurriculum? inForce, IEnumerable<int> importedDraftYears, int admissionYear) =>
        importedDraftYears.Where(year => year <= admissionYear && year > (inForce?.EffectiveFromYear ?? 0)).Select(year => (int?)year).Max();

    /// <summary>The version an approved draft replaces: the approved one with the latest first admission year before its own.</summary>
    public static int? Supersedes(IEnumerable<ApprovedCurriculum> approved, int effectiveFromYear) =>
        approved.Where(v => v.EffectiveFromYear < effectiveFromYear).MaxBy(v => v.EffectiveFromYear)?.Id;

    /// <summary>The approved version that replaces an imported one approved after it; null for every other version.</summary>
    public static int? SupersededBy(IEnumerable<ApprovedCurriculum> approved, int effectiveFromYear) =>
        approved.Where(v => v.EffectiveFromYear > effectiveFromYear).MinBy(v => v.EffectiveFromYear)?.Id;

    /// <summary>The first admission year must be a possible one. Returns the reason to refuse, or null.</summary>
    public static string? FindYearProblem(int effectiveFromYear) =>
        effectiveFromYear is < 2000 or > 2100
            ? "The first admission year must be between 2000 and 2100. Enter the year of the first batch that follows this curriculum."
            : null;

    /// <summary>An approved version stays in force for the batches that follow it. Returns the reason to refuse, or null.</summary>
    public static string? FindWithdrawalProblem(bool aBatchFollowsIt) =>
        aBatchFollowsIt
            ? "Batches follow this version, so it stays in force for them. A version can be withdrawn only while no batch follows it."
            : null;
}
