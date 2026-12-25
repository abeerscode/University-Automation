namespace UA.Facade.Rules.Academics;

/// <summary>A section of a new batch, with the rolls placed in it at admission (BR-03).</summary>
public sealed record SectionPlan(string Name, int RollFrom, int RollTo);

/// <summary>A semester of the program: Year 1 to 4, Semester 1 or 2 (BR-02).</summary>
public sealed record YearSemester(int YearNo, int SemesterNo);

/// <summary>FR-ACA-06: one batch per program and year, admitted in January (BR-02), with its sections by roll ranges (BR-03).</summary>
public static class BatchRule
{
    public const string RuleId = "FR-ACA-06";

    /// <summary>BR-04: the roll has 3 digits.</summary>
    private const int MaxSeats = 999;

    /// <summary>BR-02: 4 academic years of 2 semesters.</summary>
    private const int Semesters = 8;

    /// <summary>
    /// A batch is made for this year, or in advance for the next one. The earlier ones are imported with their students
    /// (FR-SEC-14). Returns the reason to refuse, or null.
    /// </summary>
    public static string? FindYearProblem(int admissionYear, DateOnly today) =>
        admissionYear == today.Year || admissionYear == today.Year + 1
            ? null
            : $"A batch can be made for {today.Year} or {today.Year + 1}. Choose one of these years; earlier batches are imported with their students.";

    /// <summary>The batch of a year is made on 1 January; January leaves time when the site was down that day (ACA1, open point 5).</summary>
    public static bool IsDue(DateOnly today) => today.Month == 1;

    /// <summary>Whether the parameters give possible sections. Returns the reason to refuse, or null.</summary>
    public static string? FindSizeProblem(int seats, int sectionSize) =>
        seats is < 1 or > MaxSeats || sectionSize is < 1 or > MaxSeats
            ? $"The seats per intake ({seats}) and the section size ({sectionSize}) must be from 1 to {MaxSeats}, because a roll has 3 digits (BR-04). Change the configuration parameters."
            : null;

    /// <summary>BR-03: rolls 1–40, 41–80 and 81–120 at the defaults; the last section takes the rest (Q-31).</summary>
    public static IReadOnlyList<SectionPlan> PlanSections(int seats, int sectionSize) =>
    [
        .. Enumerable.Range(0, SectionCount.For(seats, sectionSize))
            .Select(index => new SectionPlan(NameOf(index), index * sectionSize + 1, Math.Min((index + 1) * sectionSize, seats)))
    ];

    /// <summary>
    /// Seats and section size are fixed in a batch from the moment it is made. Returns the reason to refuse a change of one of the
    /// two parameters that would start with a batch made already, or null.
    /// </summary>
    /// <param name="effectiveYear">The first intake of the change.</param>
    /// <param name="lastBatchYear">The newest batch that would follow the parameter; null when there is none.</param>
    public static string? FindParameterProblem(int effectiveYear, int? lastBatchYear) =>
        lastBatchYear >= effectiveYear
            ? $"The batch of {lastBatchYear} is made already and keeps its seats and sections. A change can start with the intake of {lastBatchYear + 1}: make it from 1 January {lastBatchYear} on."
            : null;

    /// <summary>The year and semester that a batch studies on a date (BR-02); null before its first and after its last semester.</summary>
    public static YearSemester? SemesterOf(int admissionYear, DateOnly date)
    {
        var index = (date.Year - admissionYear) * 2 + (date.Month < 7 ? 0 : 1);
        return index is < 0 or >= Semesters ? null : new YearSemester(index / 2 + 1, index % 2 + 1);
    }

    /// <summary>A to Z, then AA, AB ...</summary>
    private static string NameOf(int index) => (index < 26 ? "" : NameOf(index / 26 - 1)) + (char)('A' + index % 26);
}
