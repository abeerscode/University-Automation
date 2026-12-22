using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class CurriculumCreditsTests
{
    private static IEnumerable<CreditLine> Even(decimal perSemester) =>
        Enumerable.Range(0, 8).Select(i => new CreditLine(i / 2 + 1, i % 2 + 1, 1, perSemester));

    [Fact]
    public void BR06_Eight_semesters_of_17_5_credits_make_140_and_pass_at_the_defaults() =>
        Assert.Empty(CurriculumCredits.FindProblems(Even(17.5m), 15m, 25m, 140m));

    [Theory]
    [InlineData(15, true)]
    [InlineData(25, true)]
    [InlineData(14.5, false)]
    [InlineData(25.5, false)]
    public void BR06_A_semester_carries_15_to_25_credits_both_ends_included(decimal credits, bool passes)
    {
        var lines = Even(18m).Where(l => l is not { YearNo: 2, SemesterNo: 1 }).Append(new CreditLine(2, 1, 1, credits));

        var problems = CurriculumCredits.FindProblems(lines, 15m, 25m, 100m);

        Assert.Equal(passes, problems.Count == 0);
        if (!passes)
            Assert.StartsWith("Year 2, Semester 1 has", Assert.Single(problems));
    }

    [Fact]
    public void BR06_A_program_needs_at_least_140_credits()
    {
        var problems = CurriculumCredits.FindProblems(Even(17.4m), 15m, 25m, 140m);

        Assert.Contains("139.2 credits; it needs at least 140", Assert.Single(problems));
    }

    [Fact]
    public void BR06_An_empty_semester_is_reported()
    {
        var problems = CurriculumCredits.FindProblems(Even(20m).Where(l => l is not { YearNo: 4, SemesterNo: 2 }), 15m, 25m, 140m);

        Assert.Contains(problems, p => p.StartsWith("Year 4, Semester 2 has 0 credits", StringComparison.Ordinal));
    }

    [Fact]
    public void BR06_The_limits_are_the_configured_values()
    {
        Assert.Empty(CurriculumCredits.FindProblems(Even(12m), 12m, 12m, 96m));
        Assert.NotEmpty(CurriculumCredits.FindProblems(Even(12m), 12.5m, 20m, 96m));
    }

    [Fact]
    public void BR06_A_project_over_two_semesters_counts_in_the_second_one()
    {
        var semesters = CurriculumCredits.PerSemester([new CreditLine(4, 1, 2, 6m), new CreditLine(4, 1, 1, 3m)]);

        Assert.Equal(8, semesters.Count);
        Assert.Equal(3m, semesters[6].Credits);
        Assert.Equal(6m, semesters[7].Credits);
    }
}
