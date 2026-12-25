using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Rules.Administration;
using UA.Framework.Constants;

namespace UA.Facade.Tests.Rules.Administration;

public class ParameterRuleTests
{
    private static ConfigurationParameter Parameter(
        string code, string? unit = null, ParameterDataType type = ParameterDataType.Integer, decimal? min = null, decimal? max = null) =>
        new() { Code = code, Unit = unit, DataType = type, MinValue = min, MaxValue = max };

    [Theory]
    [InlineData(ParameterAppliesFrom.NextSemester, "2027-01-01", "2027-07-01")]
    [InlineData(ParameterAppliesFrom.NextSemester, "2027-06-30", "2027-07-01")]
    [InlineData(ParameterAppliesFrom.NextSemester, "2027-07-01", "2028-01-01")] // this semester has started
    [InlineData(ParameterAppliesFrom.NextSemester, "2027-12-31", "2028-01-01")]
    [InlineData(ParameterAppliesFrom.NextBatch, "2027-01-01", "2028-01-01")]
    [InlineData(ParameterAppliesFrom.NextBatch, "2027-12-31", "2028-01-01")]
    [InlineData(ParameterAppliesFrom.Immediately, "2027-03-09", "2027-03-09")]
    public void FRSEC08_A_change_starts_with_the_next_semester_or_batch_or_at_once(ParameterAppliesFrom appliesFrom, string today, string expected) =>
        Assert.Equal(DateOnly.Parse(expected, null), ParameterRule.EffectiveFrom(appliesFrom, DateOnly.Parse(today, null)));

    [Theory]
    [InlineData(ParameterDataType.Integer, " 07 ", "7")]
    [InlineData(ParameterDataType.Integer, "7.0", null)]
    [InlineData(ParameterDataType.Integer, "-1", null)]
    [InlineData(ParameterDataType.Integer, "99999999999", null)]
    [InlineData(ParameterDataType.Integer, "", null)]
    [InlineData(ParameterDataType.Decimal, "2.50", "2.5")]
    [InlineData(ParameterDataType.Decimal, "2.505", null)]
    [InlineData(ParameterDataType.Decimal, "1,5", null)]
    [InlineData(ParameterDataType.Decimal, "1000000", null)]
    [InlineData(ParameterDataType.Text, " A\u2013 ", "A-")]
    [InlineData(ParameterDataType.Text, " ", null)]
    public void FRSEC08_A_value_is_written_in_one_way_or_refused(ParameterDataType type, string value, string? expected) =>
        Assert.Equal(expected, ParameterRule.Normalize(type, value));

    [Theory]
    [InlineData("74.99", false)]
    [InlineData("75", true)] // the specification allows no lower value
    [InlineData("100", true)]
    [InlineData("100.01", false)]
    public void BR11_The_collegiate_threshold_is_at_least_75_percent(string value, bool isAllowed) =>
        Assert.Equal(isAllowed, ParameterRule.FindProblem(
            Parameter(ParameterCodes.CollegiateThreshold, "%", ParameterDataType.Decimal, min: 75), value, partner: 60) is null);

    [Theory]
    [InlineData("4", "too low")]
    [InlineData("5", null)]
    [InlineData("30", null)]
    [InlineData("31", "too high")]
    public void FRSEC08_A_value_outside_the_limits_of_the_parameter_is_refused(string value, string? expected)
    {
        var problem = ParameterRule.FindProblem(Parameter(ParameterCodes.SessionTimeoutMinutes, "minutes", min: 5, max: 30), value, partner: null);

        if (expected is null)
            Assert.Null(problem);
        else
            Assert.Contains(expected, problem, StringComparison.Ordinal);
    }

    [Fact]
    public void FRSEC08_Zero_is_allowed_when_the_parameter_has_no_lower_limit() =>
        Assert.Null(ParameterRule.FindProblem(Parameter("ACA.SectionOverflowTolerance"), "0", partner: null));

    [Fact]
    public void FRSEC08_A_grade_point_is_at_most_4()
    {
        var parameter = Parameter("STU.GraduationCgpa", "CGPA", ParameterDataType.Decimal);

        Assert.Null(ParameterRule.FindProblem(parameter, "4", null));
        Assert.Contains("too high", ParameterRule.FindProblem(parameter, "4.01", null), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("C+", true)]
    [InlineData("D", true)]
    [InlineData("F", false)]
    [InlineData("c+", false)]
    public void BR20_The_improvement_limit_is_a_grade_of_a_passed_course(string grade, bool isAllowed) =>
        Assert.Equal(isAllowed, ParameterRule.FindProblem(Parameter("EXM.ImprovementGradeLimit", "grade", ParameterDataType.Text), grade, null) is null);

    [Theory]
    [InlineData("40", "80", false)]
    [InlineData("40", "81", true)] // more than double
    [InlineData("40", "20", false)]
    [InlineData("40", "19", true)] // less than half
    [InlineData("0", "2", false)]
    [InlineData("0", "3", true)]
    public void FRSEC08_A_change_to_more_than_double_or_less_than_half_is_large(string present, string value, bool isLarge) =>
        Assert.Equal(isLarge, ParameterRule.IsLargeChange(ParameterDataType.Integer, present, value));

    [Fact]
    public void FRSEC08_A_text_is_never_a_large_change() => Assert.False(ParameterRule.IsLargeChange(ParameterDataType.Text, "C+", "D"));

    [Theory]
    [InlineData(5, 5, 10, true)]
    [InlineData(5, 5, 9, false)]
    [InlineData(0, 5, 15, false)]
    [InlineData(5, 0, 15, false)]
    public void BR09_The_registration_and_the_late_registration_end_by_the_last_day(int registration, int late, int last, bool isAllowed) =>
        Assert.Equal(isAllowed, ParameterRule.FindRegistrationProblem(registration, late, last) is null);

    [Fact]
    public void FRSEC08_The_lower_value_of_a_pair_never_passes_the_upper_one()
    {
        Assert.Equal(ParameterCodes.SemesterCreditsMax, ParameterRule.PartnerOf(ParameterCodes.SemesterCreditsMin));
        Assert.Equal(ParameterCodes.SemesterCreditsMin, ParameterRule.PartnerOf(ParameterCodes.SemesterCreditsMax));
        Assert.Null(ParameterRule.PartnerOf(ParameterCodes.SectionSize));

        Assert.Null(ParameterRule.FindProblem(Parameter(ParameterCodes.SemesterCreditsMin), "25", partner: 25));
        Assert.Contains("higher than 25", ParameterRule.FindProblem(Parameter(ParameterCodes.SemesterCreditsMin), "26", 25), StringComparison.Ordinal);
        Assert.Null(ParameterRule.FindProblem(Parameter(ParameterCodes.SemesterCreditsMax), "15", partner: 15));
        Assert.Contains("lower than 15", ParameterRule.FindProblem(Parameter(ParameterCodes.SemesterCreditsMax), "14", 15), StringComparison.Ordinal);
    }
}
