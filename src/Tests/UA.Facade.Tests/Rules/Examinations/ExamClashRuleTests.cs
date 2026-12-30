using UA.Facade.Rules.Examinations;

namespace UA.Facade.Tests.Rules.Examinations;

/// <summary>FR-EXM-07, BR-34: Nusrat has a regular paper; the second one moves to a make-up day.</summary>
public class ExamClashRuleTests
{
    private const string Nusrat = "26101001", Rafid = "26101002";
    private static readonly DateOnly Day = new(2027, 5, 24);
    private static readonly SittingTime Morning = new(new(10, 0), new(13, 0));
    private static readonly SittingTime Afternoon = new(new(14, 0), new(17, 0));

    [Fact]
    public void BR34_The_regular_paper_stays_and_the_retake_moves()
    {
        var clash = Assert.Single(ExamClashRule.FindClashes([Sits(1, 10, "AAA", isRegular: false), Sits(2, 20, "ZZZ", isRegular: true)]));
        Assert.Equal((2, 1), (clash.Stays.EntryId, clash.Moves.EntryId));
    }

    [Fact]
    public void BR34_Papers_at_other_times_or_of_other_students_do_not_clash()
    {
        Assert.Empty(ExamClashRule.FindClashes(
        [
            Sits(1, 10, "A", true), Sits(2, 20, "B", false, time: Afternoon), Sits(3, 30, "C", false, Day.AddDays(1)), Sits(4, 20, "B", false, student: Rafid),
            Sits(5, 40, "D", false, time: new(new(13, 0), new(14, 0))) // starts when the first ends
        ]));
    }

    [Fact]
    public void BR34_Papers_that_overlap_only_partly_clash()
    {
        Assert.Single(ExamClashRule.FindClashes([Sits(1, 10, "A", true), Sits(2, 20, "B", false, time: new(new(12, 59), new(15, 0)))]));
    }

    [Fact]
    public void BR34_Of_two_papers_to_sit_again_the_later_one_moves_and_each_paper_is_named_once()
    {
        var both = ExamClashRule.FindClashes([Sits(1, 10, "A", true), Sits(2, 20, "B", false), Sits(3, 30, "C", false)]);
        Assert.Equal([2, 3], both.Select(c => c.Moves.EntryId));
        Assert.All(both, c => Assert.Equal(1, c.Stays.EntryId));

        // On a make-up day the one that is there already moves again.
        Assert.Equal(2, Assert.Single(ExamClashRule.FindClashes([Sits(2, 20, "B", false, isMakeUp: true), Sits(3, 30, "C", false)])).Moves.EntryId);
    }

    [Fact]
    public void FREXM07_Two_old_courses_with_one_paper_are_no_clash()
    {
        Assert.Empty(ExamClashRule.FindClashes([Sits(1, 10, "A", false), Sits(2, 10, "A", false)]));
    }

    [Fact]
    public void BR34_The_make_up_sitting_is_free_for_its_students_and_has_seats()
    {
        StudentSitting[] all = [Sits(1, 10, "A", true), Sits(2, 20, "B", false), Sits(3, 10, "A", true, student: Rafid)];
        Assert.Contains("sits A", ExamClashRule.FindMakeUpProblem([Nusrat], 20, Day, Morning, all, 100));
        Assert.Null(ExamClashRule.FindMakeUpProblem([Nusrat], 20, Day, Afternoon, all, 1));
        Assert.Contains("2 students", ExamClashRule.FindMakeUpProblem(["26101003"], 20, Day, Morning, [all[0]], 1));
        Assert.Null(ExamClashRule.FindMakeUpProblem(["26101003"], 20, Day, Morning, [all[0]], 2));
        Assert.Null(ExamClashRule.FindMakeUpProblem([Nusrat], 10, Day, Morning, [all[0]], 1)); // its own present sitting does not count
    }

    private static StudentSitting Sits(int entry, int course, string code, bool isRegular, DateOnly? day = null, SittingTime? time = null, string student = Nusrat, bool isMakeUp = false) =>
        new(entry, student, course, code, isRegular, isMakeUp, day ?? Day, time ?? Morning);
}
