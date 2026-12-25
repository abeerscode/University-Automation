using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class BatchRuleTests
{
    [Fact]
    public void BR03_120_seats_are_the_sections_A_B_and_C_of_40_rolls() =>
        Assert.Equal([new("A", 1, 40), new("B", 41, 80), new("C", 81, 120)], BatchRule.PlanSections(120, 40));

    [Fact]
    public void BR03_The_last_section_takes_the_rest() =>
        Assert.Equal([new("A", 1, 40), new("B", 41, 80), new("C", 81, 120), new("D", 121, 130)], BatchRule.PlanSections(130, 40));

    [Fact]
    public void BR03_After_section_Z_comes_AA()
    {
        var sections = BatchRule.PlanSections(999, 1);

        Assert.Equal(["Z", "AA", "AB"], sections.Skip(25).Take(3).Select(s => s.Name));
        Assert.Equal(("ALK", 999, 999), (sections[^1].Name, sections[^1].RollFrom, sections[^1].RollTo));
        Assert.Equal(999, sections.Select(s => s.Name).Distinct().Count());
    }

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(999, 999, true)]
    [InlineData(1000, 40, false)]
    [InlineData(0, 40, false)]
    [InlineData(120, 0, false)]
    [InlineData(120, 1000, false)]
    public void BR04_A_roll_has_3_digits(int seats, int sectionSize, bool isPossible) =>
        Assert.Equal(isPossible, BatchRule.FindSizeProblem(seats, sectionSize) is null);

    [Theory]
    [InlineData(2025, false)]
    [InlineData(2026, true)]
    [InlineData(2027, true)]
    [InlineData(2028, false)]
    public void FRACA06_A_batch_is_made_for_this_year_or_the_next(int year, bool isAllowed) =>
        Assert.Equal(isAllowed, BatchRule.FindYearProblem(year, new DateOnly(2026, 12, 26)) is null);

    [Theory]
    [InlineData("2027-01-01", true)]
    [InlineData("2027-01-31", true)]
    [InlineData("2027-02-01", false)]
    [InlineData("2026-12-31", false)]
    public void FRACA06_The_job_works_in_January(string today, bool isDue) => Assert.Equal(isDue, BatchRule.IsDue(DateOnly.Parse(today, null)));

    [Theory]
    [InlineData(2028, null, true)]
    [InlineData(2028, 2027, true)]
    [InlineData(2028, 2028, false)]
    [InlineData(2028, 2029, false)]
    public void FRACA06_A_batch_that_is_made_keeps_its_seats_and_sections(int effectiveYear, int? lastBatchYear, bool isAllowed) =>
        Assert.Equal(isAllowed, BatchRule.FindParameterProblem(effectiveYear, lastBatchYear) is null);

    [Theory]
    [InlineData("2026-12-31", null, null)]
    [InlineData("2027-01-01", 1, 1)]
    [InlineData("2027-06-30", 1, 1)]
    [InlineData("2027-07-01", 1, 2)]
    [InlineData("2028-01-01", 2, 1)]
    [InlineData("2030-12-31", 4, 2)]
    [InlineData("2031-01-01", null, null)]
    public void BR02_A_batch_studies_8_semesters_from_January(string date, int? year, int? semester)
    {
        var now = BatchRule.SemesterOf(2027, DateOnly.Parse(date, null));
        Assert.Equal((year, semester), (now?.YearNo, now?.SemesterNo));
    }

    [Theory]
    [InlineData(2025, null)]
    [InlineData(2026, 1)]
    [InlineData(2027, 1)]
    [InlineData(2028, 3)]
    [InlineData(2030, 3)]
    public void BR05_A_batch_follows_the_version_in_force_at_its_admission(int admissionYear, int? versionNo) =>
        Assert.Equal(versionNo, CurriculumVersioning.InForce([new(11, 1, 2026), new(13, 3, 2028)], admissionYear)?.VersionNo);
}
