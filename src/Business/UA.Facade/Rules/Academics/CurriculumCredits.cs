namespace UA.Facade.Rules.Academics;

/// <summary>One course line as the credit rule sees it.</summary>
/// <param name="DurationSemesters">2 for a project or thesis over two semesters.</param>
public sealed record CreditLine(int YearNo, int SemesterNo, int DurationSemesters, decimal Credits);

/// <summary>The credits of one semester of a curriculum.</summary>
public sealed record SemesterCredits(int YearNo, int SemesterNo, decimal Credits);

/// <summary>
/// BR-06: a semester carries 15 to 25 credits and a program at least 140; the exact totals are set in each curriculum.
/// The limits are configuration parameters. A project or thesis over two semesters counts in the second one, where it is
/// graded (ACA1, open point 2). BR-02: 4 years of 2 semesters.
/// </summary>
public static class CurriculumCredits
{
    public const string RuleId = "BR-06";
    public const int Years = 4;
    public const int SemestersPerYear = 2;

    /// <summary>The credits of each of the 8 semesters, in order, including the empty ones.</summary>
    public static IReadOnlyList<SemesterCredits> PerSemester(IEnumerable<CreditLine> lines)
    {
        var totals = new decimal[Years * SemestersPerYear];
        foreach (var line in lines)
        {
            var index = CurriculumPlacement.Index(line.YearNo, line.SemesterNo) + line.DurationSemesters - 1;
            if (index >= 0 && index < totals.Length)
                totals[index] += line.Credits;
        }
        return [.. totals.Select((credits, index) => new SemesterCredits(index / SemestersPerYear + 1, index % SemestersPerYear + 1, credits))];
    }

    /// <summary>The reasons why the credits do not meet BR-06; empty when they do.</summary>
    public static IReadOnlyList<string> FindProblems(
        IEnumerable<CreditLine> lines, decimal semesterMin, decimal semesterMax, decimal programMin)
    {
        var semesters = PerSemester(lines);
        var problems = new List<string>();
        foreach (var semester in semesters.Where(s => s.Credits < semesterMin || s.Credits > semesterMax))
            problems.Add($"Year {semester.YearNo}, Semester {semester.SemesterNo} has {Show(semester.Credits)} credits; a semester needs {Show(semesterMin)} to {Show(semesterMax)}. "
                + (semester.Credits < semesterMin ? "Add courses or credits." : "Move or shorten courses."));
        var total = semesters.Sum(s => s.Credits);
        if (total < programMin)
            problems.Add($"The program has {Show(total)} credits; it needs at least {Show(programMin)}. Add courses or credits.");
        return problems;
    }

    private static string Show(decimal value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
}
