using System.Globalization;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations.Enums;

namespace UA.Facade.Rules.Examinations;

/// <summary>What a student got in one test; an absent student got 0 (BR-16).</summary>
public sealed record TestMark(decimal Marks, decimal MaxMarks);

/// <summary>FR-EXM-12: the in-course marks of a theory or sessional course (BR-13, BR-14, BR-16).</summary>
public static class InCourseMarkRule
{
    public const string RuleId = "FR-EXM-12";
    public const string BestOfRuleId = "BR-13";
    public const string MakeUpRuleId = "BR-16";

    /// <summary>A course with fewer credits has fewer class tests (BR-13).</summary>
    public const decimal FullCourseCredits = 3m;

    /// <summary>BR-13: the students see the result of a test within 2 weeks.</summary>
    public const int ShowDays = 14;

    /// <summary>The parts that the course teacher marks. Attendance is computed (BR-12), and examiners mark the semester-final paper (BR-31).</summary>
    public static bool IsInCourse(CourseType courseType, MarkComponentType part) => courseType switch
    {
        CourseType.Theory => part is not (MarkComponentType.Attendance or MarkComponentType.SemesterFinal),
        CourseType.Sessional => part != MarkComponentType.Attendance,
        _ => false // the supervisors and boards mark projects, theses and internships (BR-15)
    };

    /// <summary>BR-13: the average of the best tests, on the scale of the part, to 2 decimals. Null while a test has no mark.</summary>
    /// <param name="tests">One for each test that has a mark.</param>
    /// <param name="held">How many tests the course has.</param>
    /// <param name="counted">How many of them count.</param>
    /// <param name="partMarks">The highest marks of continuous assessment in the mark scheme.</param>
    public static decimal? BestOf(IReadOnlyCollection<TestMark> tests, int held, int counted, decimal partMarks) =>
        tests.Count < held ? null : Round(tests.Select(t => t.Marks / t.MaxMarks).OrderDescending().Take(counted).Sum() / counted * partMarks);

    /// <summary>A part that is marked as a whole, on the scale of the mark scheme.</summary>
    public static decimal Scale(TestMark mark, decimal partMarks) => Round(mark.Marks / mark.MaxMarks * partMarks);

    /// <summary>The range check of one mark. Returns the reason to refuse, or null.</summary>
    public static string? FindMarkProblem(decimal marks, decimal maxMarks) =>
        marks < 0 || marks > maxMarks ? string.Create(CultureInfo.InvariantCulture, $"The marks must lie between 0 and {maxMarks:0.##}. Correct them.")
        : decimal.Round(marks, 2) != marks ? "Marks have at most 2 decimals. Correct them."
        : null;

    /// <summary>Whether a test can be added or changed. Returns the reason to refuse, or null.</summary>
    /// <param name="others">The kinds of the other tests of the course.</param>
    /// <param name="held">How many tests the course has.</param>
    public static string? FindTestProblem(AssessmentKind kind, decimal maxMarks, IReadOnlyCollection<AssessmentKind> others, int held)
    {
        if (kind is not (AssessmentKind.ClassTest or AssessmentKind.MidSemesterTest or AssessmentKind.Assignment))
            return "Choose a class test, the mid-semester test or an assignment.";
        if (maxMarks is <= 0 or > 100 || decimal.Round(maxMarks, 2) != maxMarks)
            return "The test must be marked out of more than 0 and at most 100, with at most two decimals. Correct it.";
        if (others.Count >= held)
            return string.Create(CultureInfo.InvariantCulture, $"This course has {held} tests, and all of them are there. Change one of them instead.");
        return kind != AssessmentKind.ClassTest && others.Any(o => o != AssessmentKind.ClassTest)
            ? "Only one class test can be replaced by a mid-semester test or an assignment. Choose a class test." : null;
    }

    /// <summary>BR-16: a missed class test or mid-semester test can be made up until the semester-final examination starts. Returns the reason to refuse, or null.</summary>
    /// <param name="finalStarts">The first day of the examination period; null while the calendar has none.</param>
    public static string? FindMakeUpProblem(AssessmentKind kind, DateOnly today, DateOnly? finalStarts) =>
        kind is not (AssessmentKind.ClassTest or AssessmentKind.MidSemesterTest) ? "Only a missed class test or mid-semester test can be made up. Everything else that is missed scores 0."
        : today >= finalStarts ? "The semester-final examination has started, and a make-up test is held before it. The missed test scores 0."
        : null;

    /// <summary>
    /// BR-16: whether a mark may stand for a student who was absent, or who asked for a make-up test. Without a request the absence was entered by mistake (Q-91).
    /// Returns the reason to refuse, or null.
    /// </summary>
    public static string? FindMakeUpMarkProblem(MakeUpTestStatus? request) => request switch
    {
        MakeUpTestStatus.Requested => "The request for a make-up test waits for the Chairman. Enter \"absent\" until it is approved.",
        MakeUpTestStatus.Refused => "The Chairman refused a make-up test, so the student stays absent and gets 0. Enter \"absent\".",
        _ => null
    };

    public static string NameOf(MarkComponentType part) => part switch
    {
        MarkComponentType.ContinuousAssessment => "Continuous assessment",
        MarkComponentType.SemesterFinal => "Semester final",
        MarkComponentType.LabPerformance => "Lab performance",
        MarkComponentType.FinalLabTest => "Final lab test",
        MarkComponentType.VivaVoce => "Viva voce",
        _ => part.ToString()
    };

    public static string NameOf(MarkComponentType part, AssessmentKind kind, int no) => kind switch
    {
        AssessmentKind.WholeComponent => NameOf(part),
        AssessmentKind.MidSemesterTest => "Mid-semester test",
        AssessmentKind.Assignment => "Assignment",
        _ => string.Create(CultureInfo.InvariantCulture, $"Class test {no}")
    };

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
