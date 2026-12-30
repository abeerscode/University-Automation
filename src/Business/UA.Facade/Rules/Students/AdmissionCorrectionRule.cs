using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.Rules.Common;

namespace UA.Facade.Rules.Students;

/// <summary>
/// FR-STU-16: the date of the admission and the number of earlier readmissions come from the old records, so they can be wrong. The
/// right ones must fit the rest of the record as at the import (<see cref="StudentImportRule"/>, BR-24).
/// </summary>
public static class AdmissionCorrectionRule
{
    /// <summary>Returns the reason to refuse, or null.</summary>
    /// <param name="admissionYear">The year of the batch of the admission.</param>
    /// <param name="admittedOn">The right date.</param>
    /// <param name="placements">All placements of the student, each with its section and batch.</param>
    /// <param name="statuses">The status history of the student.</param>
    /// <param name="maxReadmissions">The parameter STU.ReadmissionsAllowed.</param>
    public static string? FindProblem(
        int admissionYear, DateOnly admittedOn, int earlierReadmissions, IReadOnlyCollection<StudentPlacement> placements,
        IReadOnlyCollection<StudentStatusHistory> statuses, int maxReadmissions, DateOnly today)
    {
        if (earlierReadmissions < 0)
            return "The number of earlier readmissions cannot be below 0. Correct it.";
        var standing = StudentHistory.Standing(placements);
        var migrated = standing.Single(p => p.Cause == PlacementCause.Migration);
        var currentYear = migrated.Section.Batch.AdmissionYear;
        if (StudentImportRule.FindBatchProblem(
                new MigratedStudent(admissionYear, currentYear, admittedOn, currentYear == admissionYear ? null : migrated.StartDate, earlierReadmissions),
                maxReadmissions, today) is { } problem)
            return problem;

        // The import dated its own entries with the admission of the old records. They keep that day, also after a correction, so they
        // are known by the day of the migration, not by the date on the record now. Everything else happened after the admission.
        var imported = currentYear == admissionYear ? placements.Where(p => p.Cause == PlacementCause.Migration).Select(p => p.StartDate).ToHashSet() : [];
        var next = standing.Select(p => p.StartDate).Concat(StudentHistory.Standing(statuses).Select(h => h.EffectiveDate)).Where(d => !imported.Contains(d)).ToList();
        return next.Count > 0 && next.Min() < admittedOn
            ? $"The history has an entry from {DateText.Show(next.Min())}, and the admission comes before it. Enter that day or an earlier one."
            : null;
    }
}
