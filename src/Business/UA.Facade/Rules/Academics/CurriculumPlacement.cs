namespace UA.Facade.Rules.Academics;

/// <summary>
/// Where a course may stand in a curriculum: BR-02 (4 years of 2 semesters), BR-07 and FR-EXM-17 (only a project or thesis
/// may run over two semesters, and it must end within the program), BR-08 (a prerequisite is a course of an earlier semester
/// of the same curriculum, finished before the course starts).
/// </summary>
public static class CurriculumPlacement
{
    /// <summary>0 for Year 1, Semester 1, up to 7 for Year 4, Semester 2.</summary>
    public static int Index(int yearNo, int semesterNo) => (yearNo - 1) * CurriculumCredits.SemestersPerYear + semesterNo - 1;

    /// <summary>Year, semester and duration of one line. Returns the reason to refuse, or null.</summary>
    public static string? FindProblem(int yearNo, int semesterNo, int durationSemesters, bool isProjectOrThesis)
    {
        if (yearNo is < 1 or > CurriculumCredits.Years)
            return "The year must be 1 to 4. Choose the year of the program.";
        if (semesterNo is < 1 or > CurriculumCredits.SemestersPerYear)
            return "The semester must be 1 or 2. Choose the semester of the year.";
        if (durationSemesters == 1)
            return null;
        if (durationSemesters != 2 || !isProjectOrThesis)
            return "Only a project or thesis may run over two semesters. Choose one semester, or a project or thesis mark scheme.";
        return yearNo == CurriculumCredits.Years && semesterNo == CurriculumCredits.SemestersPerYear
            ? "A project or thesis over two semesters cannot start in the last semester. Start it in Year 4, Semester 1."
            : null;
    }

    /// <summary>
    /// Whether a course may require another one: the required course is graded before the course starts. A course over two
    /// semesters is graded in its second one.
    /// </summary>
    public static bool IsEarlier(int requiredYear, int requiredSemester, int requiredDuration, int yearNo, int semesterNo) =>
        Index(requiredYear, requiredSemester) + requiredDuration - 1 < Index(yearNo, semesterNo);
}
