using System.Globalization;
using UA.Entities.Students.Enums;

namespace UA.Facade.Rules.Students;

/// <summary>BR-03: a section may exceed its capacity by at most 5 students (configurable).</summary>
public static class SectionSeats
{
    public const string RuleId = "BR-03";

    /// <summary>
    /// A suspended student may return to the same section, so the seat is kept. One who awaits readmission joins another batch
    /// (STU1, open point 2).
    /// </summary>
    public static bool Counts(StudentStatus status) => status is StudentStatus.Active or StudentStatus.Suspended;

    /// <summary>Returns the reason to refuse, or null.</summary>
    /// <param name="section">The name of the section, for the message.</param>
    /// <param name="capacity">Its size.</param>
    /// <param name="tolerance">The parameter ACA.SectionOverflowTolerance.</param>
    /// <param name="students">How many students would take a seat, with the new one.</param>
    public static string? FindProblem(string section, int capacity, int tolerance, int students) =>
        students > capacity + tolerance
            ? string.Create(CultureInfo.InvariantCulture,
                $"Section {section} is full: it holds at most {capacity + tolerance} students ({capacity} and {tolerance} more). Choose another section of the batch.")
            : null;
}
