namespace UA.Facade.Rules.Academics;

/// <summary>A batch as the reconciliation sees it.</summary>
/// <param name="FollowedYear">The first admission year of the curriculum version the batch follows.</param>
public sealed record MigratedBatch(int AdmissionYear, int Seats, int FollowedYear, IReadOnlyList<RollRange> Sections);

/// <summary>
/// FR-SEC-14: the batches that run at go-live are imported and compared with the official lists (A-07). BR-02: a batch runs
/// until 31 December of its admission year + 6, at the maximum duration of 7 years.
/// </summary>
public static class MigrationRule
{
    public const string RuleId = "FR-SEC-14";

    /// <summary>The first admission year whose students may still study in this year.</summary>
    public static int FirstRunningYear(int currentYear, int maximumDurationYears) => currentYear - maximumDurationYears + 1;

    /// <summary>Whether a batch of this year is imported. Returns the reason to refuse, or null.</summary>
    public static string? FindBatchYearProblem(int admissionYear, int currentYear, int maximumDurationYears)
    {
        if (admissionYear > currentYear)
            return $"The batch of {admissionYear} is not admitted yet. The Registrar makes it under Batches and sections; leave it out of the file.";
        var first = FirstRunningYear(currentYear, maximumDurationYears);
        return admissionYear < first
            ? $"The batch of {admissionYear} is past its {maximumDurationYears} years (BR-02), so it no longer runs. Leave it out; the import takes batches from {first} on."
            : null;
    }

    /// <summary>Whether a curriculum of this first admission year is imported. Returns the reason to refuse, or null.</summary>
    public static string? FindCurriculumYearProblem(int effectiveFromYear, int currentYear) =>
        CurriculumVersioning.FindYearProblem(effectiveFromYear)
        ?? (effectiveFromYear > currentYear
            ? $"The curriculum from {effectiveFromYear} is for a batch that is not admitted yet. The department writes it under Curricula; leave it out of the file."
            : null);

    /// <summary>
    /// BR-05: whether an imported batch gets the curriculum that its row names: the approved one in force at its admission.
    /// Returns the reason to refuse, or null.
    /// </summary>
    /// <param name="program">The code of the program, for the message.</param>
    /// <param name="admissionYear">The admission year of the batch.</param>
    /// <param name="namedYear">The first admission year of the curriculum that the row names.</param>
    /// <param name="approved">The approved curriculum versions of the program.</param>
    /// <param name="importedDraftYears">The first admission years of its imported drafts.</param>
    public static string? FindBatchCurriculumProblem(
        string program, int admissionYear, int namedYear, IEnumerable<ApprovedCurriculum> approved, IEnumerable<int> importedDraftYears)
    {
        var inForce = CurriculumVersioning.InForce(approved, admissionYear);
        if (CurriculumVersioning.FindWaitingYear(inForce, importedDraftYears, admissionYear) is { } waiting)
            return $"The imported curriculum of {program} from {waiting} is still a draft. The Registrar approves or withdraws it first, under Curricula.";
        if (inForce is null)
            return $"{program} has no approved curriculum for the batch of {admissionYear} (BR-05). Import it, and let the Registrar approve it.";
        return inForce.EffectiveFromYear == namedYear
            ? null
            : $"The curriculum in force for the batch of {admissionYear} is the one from {inForce.EffectiveFromYear} (BR-05). Correct the year, or import the missing curriculum.";
    }

    /// <summary>What does not fit in an existing batch; empty when it is complete.</summary>
    /// <param name="batch">The batch with its sections.</param>
    /// <param name="approved">The approved curriculum versions of its program.</param>
    public static IReadOnlyList<string> FindBatchProblems(MigratedBatch batch, IEnumerable<ApprovedCurriculum> approved)
    {
        var problems = new List<string>();
        if (CurriculumVersioning.InForce(approved, batch.AdmissionYear) is { } inForce && inForce.EffectiveFromYear != batch.FollowedYear)
            problems.Add($"It follows the curriculum from {batch.FollowedYear}, but version {inForce.VersionNo} from {inForce.EffectiveFromYear} was in force (BR-05). Check the first admission years of the curricula.");
        if (batch.Sections.Count == 0)
        {
            problems.Add("It has no sections. Import them.");
            return problems;
        }
        if (SectionRule.FindGaps(batch.Sections, batch.Seats) is { Count: > 0 } gaps)
            problems.Add($"No section takes the rolls {string.Join(", ", gaps.Select(SectionRule.Show))}. Import the missing section, or check the seats.");
        if (batch.Sections.Max(s => s.To) is var last && last > batch.Seats)
            problems.Add($"The sections go up to roll {last}, but the batch has {batch.Seats} seats. Check both numbers.");
        return problems;
    }
}
