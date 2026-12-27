using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class MigrationRuleTests
{
    private static readonly ApprovedCurriculum[] Approved = [new(1, 1, 2018), new(2, 2, 2024)];

    [Theory]
    [InlineData(2020, "past its 7 years")]
    [InlineData(2021, null)] // may finish until 31 December 2027
    [InlineData(2027, null)]
    [InlineData(2028, "not admitted yet")]
    public void BR02_The_batches_of_the_last_seven_years_run(int admissionYear, string? expected)
    {
        var problem = MigrationRule.FindBatchYearProblem(admissionYear, currentYear: 2027, maximumDurationYears: 7);

        if (expected is null)
            Assert.Null(problem);
        else
            Assert.Contains(expected, problem);
    }

    [Theory]
    [InlineData(1999, false)]
    [InlineData(2015, true)]
    [InlineData(2027, true)]
    [InlineData(2028, false)]
    public void FRSEC14_A_curriculum_is_imported_when_a_batch_was_admitted_under_it(int year, bool isImported) =>
        Assert.Equal(isImported, MigrationRule.FindCurriculumYearProblem(year, currentYear: 2027) is null);

    [Theory]
    [InlineData(2023, 2018, null, null)]
    [InlineData(2025, 2024, null, null)]
    [InlineData(2025, 2018, null, "is the one from 2024")]
    [InlineData(2017, 2015, null, "no approved curriculum")]
    [InlineData(2023, 2018, 2022, "from 2022 is still a draft")]
    [InlineData(2017, 2016, 2016, "from 2016 is still a draft")]
    [InlineData(2023, 2018, 2024, null)] // this draft is for later batches
    [InlineData(2025, 2024, 2020, null)] // an approved version is newer than this draft
    public void BR05_An_imported_batch_follows_the_version_in_force_at_its_admission(int admissionYear, int namedYear, int? draftYear, string? expected)
    {
        var problem = MigrationRule.FindBatchCurriculumProblem("BSC-CSE", admissionYear, namedYear, Approved, draftYear is { } year ? [year] : []);

        if (expected is null)
            Assert.Null(problem);
        else
            Assert.Contains(expected, problem);
    }

    [Fact]
    public void FRSEC14_A_batch_with_its_curriculum_and_all_sections_is_complete() =>
        Assert.Empty(MigrationRule.FindBatchProblems(new MigratedBatch(2025, 120, 2024, [new(1, 40), new(41, 80), new(81, 120)]), Approved));

    [Theory]
    [InlineData(2018, 120, 1, 120, "follows the curriculum from 2018, but version 2 from 2024")]
    [InlineData(2024, 120, 1, 80, "No section takes the rolls 81–120")]
    [InlineData(2024, 120, 1, 125, "up to roll 125, but the batch has 120 seats")]
    public void FRSEC14_What_does_not_fit_is_named(int followed, int seats, int from, int to, string expected) =>
        Assert.Contains(expected, Assert.Single(MigrationRule.FindBatchProblems(new MigratedBatch(2025, seats, followed, [new(from, to)]), Approved)));

    [Fact]
    public void FRSEC14_A_batch_without_sections_is_named() =>
        Assert.Contains("no sections", Assert.Single(MigrationRule.FindBatchProblems(new MigratedBatch(2025, 120, 2024, []), Approved)));
}
