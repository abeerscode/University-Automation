using UA.Facade.Rules.Examinations;

namespace UA.Facade.Tests.Rules.Examinations;

public class GradingScaleRuleTests
{
    private static readonly GradeLine[] Ugc =
    [
        new("A+", 4.00m, 80), new("A", 3.75m, 75), new("A-", 3.50m, 70), new("B+", 3.25m, 65), new("B", 3.00m, 60),
        new("B-", 2.75m, 55), new("C+", 2.50m, 50), new("C", 2.25m, 45), new("D", 2.00m, 40), new("F", 0, 0)
    ];

    [Theory]
    [InlineData(100, "A+", 4.00)]
    [InlineData(80, "A+", 4.00)]
    [InlineData(79.99, "A", 3.75)] // no rounding to a whole number
    [InlineData(75, "A", 3.75)]
    [InlineData(74.99, "A-", 3.50)]
    [InlineData(70, "A-", 3.50)]
    [InlineData(65, "B+", 3.25)]
    [InlineData(60, "B", 3.00)]
    [InlineData(55, "B-", 2.75)]
    [InlineData(50, "C+", 2.50)]
    [InlineData(45, "C", 2.25)]
    [InlineData(40, "D", 2.00)]
    [InlineData(39.99, "F", 0)]
    [InlineData(0, "F", 0)]
    public void BR18_An_interval_includes_its_lower_bound_and_not_the_upper_one(double total, string letter, double point)
    {
        var grade = GradingScaleRule.GradeOf((decimal)total, Ugc);

        Assert.Equal((letter, (decimal)point), (grade.Letter, grade.Point));
    }

    [Fact]
    public void BR18_The_UGC_scale_is_accepted_in_any_order_and_may_leave_a_grade_out()
    {
        Assert.Null(GradingScaleRule.FindProblem(Ugc));
        Assert.Null(GradingScaleRule.FindProblem([.. Ugc.Reverse()]));
        Assert.Null(GradingScaleRule.FindProblem([.. Ugc.Where(g => g.Letter != "B-")]));
    }

    public static TheoryData<string, GradeLine, string> WrongLines => new()
    {
        { "F", new("F", 0, 5), "must start at 0" },
        { "F", new("F", 1, 0), "must start at 0" },
        { "A", new("E", 3.75m, 75), "does not exist" },
        { "A", new("A+", 3.75m, 75), "twice" },
        { "D", new("C", 2.00m, 40), "twice" },
        { "A+", new("A+", 4.01m, 80), "from 0 to 4" },
        { "A+", new("A+", 4.00m, 100), "below 100" },
        { "A+", new("A+", 4.00m, 80.005m), "2 decimals" },
        { "A+", new("A+", 4.00m, 75), "more marks than A" },
        { "A+", new("A+", 3.75m, 80), "more points than A" }
    };

    [Theory]
    [MemberData(nameof(WrongLines))]
    public void BR18_A_scale_with_a_wrong_line_is_refused(string replaced, GradeLine line, string problem) =>
        Assert.Contains(problem, GradingScaleRule.FindProblem([.. Ugc.Where(g => g.Letter != replaced), line]), StringComparison.Ordinal);

    [Fact]
    public void BR18_A_scale_needs_the_grade_F_and_the_pass_grade_D()
    {
        Assert.Contains("grade F", GradingScaleRule.FindProblem([.. Ugc.Where(g => g.Letter != "F")]), StringComparison.Ordinal);
        Assert.Contains("pass grade D", GradingScaleRule.FindProblem([.. Ugc.Where(g => g.Letter != "D")]), StringComparison.Ordinal);
    }
}
