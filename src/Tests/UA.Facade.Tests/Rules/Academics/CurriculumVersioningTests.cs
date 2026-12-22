using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class CurriculumVersioningTests
{
    private static readonly ApprovedCurriculum[] Approved = [new(1, 1, 2018), new(2, 2, 2024)];

    [Fact]
    public void BR05_A_version_for_the_year_after_the_latest_approved_one_may_be_approved() =>
        Assert.Null(CurriculumVersioning.FindApprovalProblem(2025, Approved, [2023, 2024]));

    [Theory]
    [InlineData(2024)]
    [InlineData(2020)]
    public void BR05_A_version_for_a_year_already_covered_by_a_later_or_equal_approved_one_is_refused(int year) =>
        Assert.Contains("Version 2 applies from 2024", CurriculumVersioning.FindApprovalProblem(year, Approved, []));

    [Fact]
    public void BR05_A_batch_of_the_first_year_keeps_its_version() =>
        Assert.Contains("2026 or later", CurriculumVersioning.FindApprovalProblem(2025, Approved, [2025]));

    [Fact]
    public void BR05_A_batch_of_an_earlier_year_does_not_block() =>
        Assert.Null(CurriculumVersioning.FindApprovalProblem(2026, Approved, [2025]));

    [Fact]
    public void BR05_The_first_version_of_a_program_needs_nothing_before_it()
    {
        Assert.Null(CurriculumVersioning.FindApprovalProblem(2027, [], []));
        Assert.Null(CurriculumVersioning.Supersedes([]));
    }

    [Fact]
    public void BR05_The_new_version_replaces_the_approved_one_with_the_latest_year() =>
        Assert.Equal(2, CurriculumVersioning.Supersedes(Approved));

    [Fact]
    public void BR05_A_version_that_a_batch_follows_cannot_be_withdrawn()
    {
        Assert.NotNull(CurriculumVersioning.FindWithdrawalProblem(aBatchFollowsIt: true));
        Assert.Null(CurriculumVersioning.FindWithdrawalProblem(aBatchFollowsIt: false));
    }
}
