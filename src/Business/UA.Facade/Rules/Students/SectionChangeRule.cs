using UA.Entities.Students;
using UA.Entities.Students.Enums;

namespace UA.Facade.Rules.Students;

/// <summary>
/// FR-STU-06, BR-03: a section changes only with the approval of the Chairman, and inside the batch. Another batch needs a
/// readmission (BR-24).
/// </summary>
public static class SectionChangeRule
{
    public const string RuleId = "FR-STU-06";

    /// <summary>Only a student with a seat can move to another one; who awaits readmission gets a section with the next batch.</summary>
    public static bool MayMove(StudentStatus status) => SectionSeats.Counts(status);

    /// <summary>A move to another section. Returns the reason to refuse, or null. The seats are checked by <see cref="SectionSeats"/>.</summary>
    /// <param name="rows">All placements of the student, each with its section.</param>
    /// <param name="status">The status in force.</param>
    /// <param name="sectionId">The new section.</param>
    /// <param name="isInBatch">Whether it belongs to the present batch.</param>
    /// <param name="startDate">The first day there.</param>
    /// <param name="today">The date in Dhaka.</param>
    public static string? FindMoveProblem(
        IReadOnlyCollection<StudentPlacement> rows, StudentStatus status, int sectionId, bool isInBatch, DateOnly startDate, DateOnly today)
    {
        if (!MayMove(status))
            return $"The student has the status {StudentStatusText.Of(status)} and takes no seat in a section, so there is nothing to change.";
        if (!isInBatch)
            return "This section belongs to another batch. A student joins another batch only with a readmission. Choose a section of the present batch.";
        var current = StudentHistory.Standing(rows)[^1];
        return current.SectionId == sectionId
            ? "The student is in this section already. Choose another one."
            : StudentHistory.FindDateProblem(startDate, current.StartDate, null, today);
    }

    /// <summary>Only a section change has a date of its own; every other placement follows from the admission or a readmission.</summary>
    public static bool IsCorrectable(IReadOnlyCollection<StudentPlacement> rows, StudentPlacement row) =>
        row.Cause == PlacementCause.SectionChange && StudentHistory.Standing(rows).Contains(row);

    /// <summary>Another first day for a section change. Returns the reason to refuse, or null.</summary>
    public static string? FindCorrectionProblem(IReadOnlyCollection<StudentPlacement> rows, StudentPlacement wrong, DateOnly startDate, DateOnly today)
    {
        if (!IsCorrectable(rows, wrong))
            return "This entry is no section change, or it has been corrected already. Choose another entry.";
        if (wrong.StartDate == startDate)
            return "This is the date of the entry already. Enter the right date.";
        var standing = StudentHistory.Standing(rows).ToList();
        var position = standing.IndexOf(wrong);
        return StudentHistory.FindDateProblem(startDate, standing[position - 1].StartDate,
            position < standing.Count - 1 ? standing[position + 1].StartDate : null, today);
    }
}
