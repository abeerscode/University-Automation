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
        Assert.Null(CurriculumVersioning.Supersedes([], 2027));
    }

    [Fact]
    public void BR05_The_new_version_replaces_the_approved_one_with_the_latest_year() =>
        Assert.Equal(2, CurriculumVersioning.Supersedes(Approved, 2027));

    [Theory]
    [InlineData(2015, null, 1)]
    [InlineData(2020, 1, 2)]
    [InlineData(2026, 2, null)]
    public void FRSEC14_An_imported_version_fits_between_the_approved_ones(int year, int? supersedes, int? supersededBy)
    {
        Assert.Null(CurriculumVersioning.FindApprovalProblem(year, Approved, [2018, 2024, 2025], isImported: true));
        Assert.Equal((supersedes, supersededBy), (CurriculumVersioning.Supersedes(Approved, year), CurriculumVersioning.SupersededBy(Approved, year)));
    }

    [Theory]
    [InlineData(2020, 2020, true)] // this batch follows version 1, and version 2020 was in force
    [InlineData(2020, 2023, true)]
    [InlineData(2020, 2024, false)] // follows version 2
    [InlineData(2020, 2019, false)]
    [InlineData(2026, 2030, true)]
    public void BR05_An_imported_version_comes_before_the_batches_it_applies_to(int year, int batchYear, bool isRefused)
    {
        var problem = CurriculumVersioning.FindApprovalProblem(year, Approved, [batchYear], isImported: true);

        Assert.Equal(isRefused, problem?.Contains($"The batch of {batchYear} has been made already", StringComparison.Ordinal) ?? false);
        Assert.Equal(isRefused, problem is not null);
    }

    [Fact]
    public void FRSEC14_An_imported_version_needs_a_free_first_admission_year() =>
        Assert.Contains("Version 2 applies from 2024 already", CurriculumVersioning.FindApprovalProblem(2024, Approved, [], isImported: true));

    [Theory]
    [InlineData(1999, false)]
    [InlineData(2000, true)]
    [InlineData(2100, true)]
    [InlineData(2101, false)]
    public void FRACA02_The_first_admission_year_is_a_possible_one(int year, bool isPossible) =>
        Assert.Equal(isPossible, CurriculumVersioning.FindYearProblem(year) is null);

    [Fact]
    public void BR05_A_version_that_a_batch_follows_cannot_be_withdrawn()
    {
        Assert.NotNull(CurriculumVersioning.FindWithdrawalProblem(aBatchFollowsIt: true));
        Assert.Null(CurriculumVersioning.FindWithdrawalProblem(aBatchFollowsIt: false));
    }
}
