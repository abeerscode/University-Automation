using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Examinations;

namespace UA.Facade.Tests.Rules.Examinations;

/// <summary>The form is open from 1 to 5 June and late from 8 to 10 June 2027.</summary>
public class ExamEntryRuleTests
{
    private static readonly EntryWindow Window = new(Days(1, 5), Days(8, 10), new DateOnly(2027, 6, 10), Days(15, 28));

    private static DayRange Days(int first, int last) => new(new DateOnly(2027, 6, first), new DateOnly(2027, 6, last));

    [Theory]
    [InlineData(1, EntryPhase.Open)]
    [InlineData(5, EntryPhase.Open)]
    [InlineData(6, EntryPhase.Late)] // no work on 6 and 7 June
    [InlineData(10, EntryPhase.Late)]
    [InlineData(11, EntryPhase.Closed)]
    public void BR33_The_form_has_two_windows(int day, EntryPhase phase) => Assert.Equal(phase, ExamEntryRule.PhaseOn(Window, new DateOnly(2027, 6, day)));

    [Fact]
    public void BR33_Before_the_first_day_the_form_is_ahead_and_a_special_examination_has_one_window()
    {
        Assert.Equal(EntryPhase.Ahead, ExamEntryRule.PhaseOn(Window, new DateOnly(2027, 5, 31)));
        Assert.Equal(EntryPhase.Closed, ExamEntryRule.PhaseOn(Window with { Late = null }, new DateOnly(2027, 6, 6)));
    }

    [Theory]
    [InlineData(EntryPhase.Open, true, true, false, true, null)]
    [InlineData(EntryPhase.Late, true, true, false, true, null)]
    [InlineData(EntryPhase.Open, true, false, true, true, null)] // only retakes left after Year 4
    [InlineData(EntryPhase.Open, false, true, false, true, "Only an Active student")] // FR-STU-04
    [InlineData(EntryPhase.Ahead, true, true, false, true, "not open yet")]
    [InlineData(EntryPhase.Closed, true, true, false, true, "is over")]
    [InlineData(EntryPhase.Open, true, false, false, true, "not registered")] // FR-ACA-09
    [InlineData(EntryPhase.Open, true, true, false, false, "no course")]
    public void BR33_A_registered_Active_student_submits_in_the_window(EntryPhase phase, bool isActive, bool isRegistered, bool onlyRetakes, bool hasCourses, string? problem) =>
        AssertProblem(problem, ExamEntryRule.FindProblem(phase, isActive, isRegistered, onlyRetakes, hasCourses, []));

    [Fact]
    public void BR33_A_course_without_a_committee_is_named() =>
        AssertProblem("CSE 1101, CSE 1102 is not set up", ExamEntryRule.FindProblem(EntryPhase.Open, true, true, false, true, ["CSE 1101", "CSE 1102"]));

    [Theory]
    [InlineData(EntryPhase.Open, true, false, false, false)]
    [InlineData(EntryPhase.Late, true, false, false, true)]
    [InlineData(EntryPhase.Late, false, true, false, true)] // Q-90
    [InlineData(EntryPhase.Late, false, false, false, false)] // a course was only taken off
    [InlineData(EntryPhase.Late, false, true, true, false)] // the form has its fine
    [InlineData(EntryPhase.Open, false, true, false, false)]
    public void BR39_The_late_fine_is_charged_once(EntryPhase phase, bool isNew, bool adds, bool isLate, bool costs) =>
        Assert.Equal(costs, ExamEntryRule.CostsLateFine(phase, isNew, adds, isLate));

    private static void AssertProblem(string? expected, string? actual)
    {
        if (expected is null)
            Assert.Null(actual);
        else
            Assert.Contains(expected, actual, StringComparison.Ordinal);
    }
}
