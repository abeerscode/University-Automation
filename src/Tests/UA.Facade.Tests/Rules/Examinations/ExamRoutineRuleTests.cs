using System.Globalization;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Examinations;

namespace UA.Facade.Tests.Rules.Examinations;

/// <summary>FR-EXM-06, BR-29, BR-34.</summary>
public class ExamRoutineRuleTests
{
    private static readonly SittingTime Morning = new(new(10, 0), new(13, 0));
    private static readonly SittingTime Afternoon = new(new(14, 0), new(17, 0));
    private static readonly DateOnly[] Days = [.. Enumerable.Range(0, 10).Select(new DateOnly(2027, 5, 20).AddDays)];

    [Fact]
    public void BR29_No_batch_sits_twice_on_a_day_and_nobody_lacks_a_seat()
    {
        List<PaperToPlan> papers = [.. Enumerable.Range(1, 6).SelectMany(batch => Enumerable.Range(1, 5).Select(no => Paper((batch * 10) + no, batch, 40)))];

        var plan = ExamRoutineRule.Plan(papers, Days, [Morning, Afternoon], 80, []);

        Assert.Empty(plan.Unplaced);
        Assert.Equal(30, plan.Papers.Select(p => p.PaperId).Distinct().Count());
        Assert.All(plan.Papers.GroupBy(p => (p.PaperId / 10, p.Date)), g => Assert.Single(g));
        Assert.All(plan.Papers.GroupBy(p => (p.Date, p.Time)), g => Assert.InRange(g.Count(), 1, 2)); // 2 x 40 students in 80 seats
    }

    [Fact]
    public void FREXM06_The_form_starts_with_the_sittings_that_most_papers_use()
    {
        SittingTime own = new(new(9, 30), new(12, 30));
        Assert.Equal([Morning, Afternoon], ExamRoutineRule.TimesOf([new(1, Days[0], own), new(2, Days[1], Morning), new(3, Days[2], Morning), new(4, Days[0], Afternoon)]));
        Assert.Equal((40, 48), (ExamRoutineRule.SeatsOf(8, 6, 40), ExamRoutineRule.SeatsOf(8, 6, 60)));
    }

    [Fact]
    public void FREXM06_The_papers_of_a_batch_are_spread_over_the_period()
    {
        var plan = ExamRoutineRule.Plan([.. Enumerable.Range(1, 4).Select(no => Paper(no, 1, 30))], Days, [Morning], 100, []);

        Assert.Equal([Days[0], Days[3], Days[6], Days[9]], plan.Papers.Select(p => p.Date));
        Assert.Equal([1, 2, 3, 4], plan.Papers.Select(p => p.PaperId));
    }

    [Fact]
    public void FREXM06_What_has_no_room_is_named_and_not_squeezed_in()
    {
        var plan = ExamRoutineRule.Plan([Paper(1, 1, 30), Paper(2, 1, 30), Paper(3, 1, 30), Paper(4, 2, 101)], [Days[0], Days[1]], [Morning, Afternoon], 100, []);

        Assert.Equal([1, 2], plan.Papers.Select(p => p.PaperId).Order());
        Assert.Equal([3, 4], plan.Unplaced.Select(p => p.Id).Order());
    }

    [Fact]
    public void FREXM06_A_paper_placed_by_hand_stays()
    {
        var plan = ExamRoutineRule.Plan([Paper(1, 1, 30), Paper(2, 1, 30)], Days, [Morning], 100, [new PlannedPaper(1, Days[9], Afternoon, IsFixed: true)]);

        Assert.Equal((Days[9], Afternoon), plan.Papers.Where(p => p.PaperId == 1).Select(p => (p.Date, p.Time)).Single());
        Assert.NotEqual(Days[9], plan.Papers.Single(p => p.PaperId == 2).Date);
    }

    [Fact]
    public void BR34_A_retake_student_gets_no_clash_where_another_sitting_is_free()
    {
        // S1 of batch 2 repeats the paper of batch 1.
        PaperToPlan[] papers = [new(1, [1], "A", ["N1", "N2", "S1"]), new(2, [2], "B", ["S1", "S2"])];

        var plan = ExamRoutineRule.Plan(papers, [Days[0]], [Morning, Afternoon], 100, []);

        Assert.Equal(2, plan.Papers.Select(p => p.Time).Distinct().Count());
        var byId = papers.ToDictionary(p => p.Id);
        Assert.Equal(1, ExamRoutineRule.CountClashes(papers[1], Days[0], Morning, byId, [new PlannedPaper(1, Days[0], Morning)]));
        Assert.Equal(0, ExamRoutineRule.CountClashes(papers[1], Days[0], Afternoon, byId, [new PlannedPaper(1, Days[0], Morning)]));
    }

    [Fact]
    public void BR29_A_course_that_two_batches_take_keeps_the_day_free_for_both()
    {
        var shared = new PaperToPlan(1, [1, 2], "A", ["N1", "M1"]);
        var papers = new[] { shared, Paper(2, 2, 5), Paper(3, 3, 5) }.ToDictionary(p => p.Id);
        PlannedPaper[] planned = [new(1, Days[0], Morning)];

        Assert.Contains("sits A on this day", ExamRoutineRule.FindProblem(papers[2], Days[0], Afternoon, papers, planned, 100));
        Assert.Null(ExamRoutineRule.FindProblem(papers[3], Days[0], Afternoon, papers, planned, 100));
    }

    [Theory]
    [InlineData(70, true)]
    [InlineData(71, false)]
    public void FREXM06_Overlapping_sittings_share_the_seats(int students, bool fits)
    {
        PaperToPlan[] papers = [Paper(1, 1, 30), Paper(2, 2, students)];
        var late = new SittingTime(new(12, 0), new(15, 0));

        Assert.Equal(fits, ExamRoutineRule.FindProblem(papers[1], Days[0], late, papers.ToDictionary(p => p.Id), [new PlannedPaper(1, Days[0], Morning)], 100) is null);
        Assert.Null(ExamRoutineRule.FindProblem(papers[1], Days[0], new SittingTime(new(13, 0), new(16, 0)), papers.ToDictionary(p => p.Id), [new PlannedPaper(1, Days[0], Morning)], 100));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("10-13", true)]
    [InlineData("10-13,13-16", true)]
    [InlineData("10-13,12-15", false)]
    [InlineData("13-10", false)]
    public void FREXM06_The_sittings_of_a_day_follow_each_other(string text, bool isRight)
    {
        List<SittingTime> times = [.. text.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Split('-').Select(h => new TimeOnly(int.Parse(h, CultureInfo.InvariantCulture), 0)).ToArray())
            .Select(t => new SittingTime(t[0], t[1]))];
        Assert.Equal(isRight, ExamRoutineRule.FindTimesProblem(times) is null);
    }

    [Fact]
    public void FREXM06_Holidays_are_no_examination_days() =>
        Assert.Equal(8, ExamRoutineRule.DaysOf(new DayRange(new(2027, 5, 20), new(2027, 5, 29)), day => day.DayOfWeek == DayOfWeek.Friday).Count);

    private static PaperToPlan Paper(int id, int batch, int students) =>
        new(id, [batch], $"C-{id:00}", [.. Enumerable.Range(1, students).Select(n => $"{batch}-{n}")]);
}
