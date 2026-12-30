using System.Globalization;
using UA.Entities.Academics.Enums;
using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class AttendanceRuleTests
{
    private static readonly AttendanceBand[] Default = [new(90, 10), new(85, 9), new(80, 8), new(75, 7), new(70, 6), new(65, 5), new(60, 4), new(0, 0)];
    private static readonly DayRange Semester = Days("2027-01-01", "2027-06-30");

    private static DateOnly Day(string date) => DateOnly.Parse(date, CultureInfo.InvariantCulture);

    private static DayRange Days(string first, string last) => new(Day(first), Day(last));

    [Fact]
    public void BR10_Late_counts_as_present_and_an_excused_absence_is_left_out()
    {
        (DateOnly, AttendanceStatus)[] records =
        [
            (Day("2027-02-01"), AttendanceStatus.Present), (Day("2027-02-02"), AttendanceStatus.Late), (Day("2027-02-03"), AttendanceStatus.Absent),
            (Day("2027-02-08"), AttendanceStatus.Absent), // excused
            (Day("2027-02-09"), AttendanceStatus.Present) // came although excused
        ];

        var tally = AttendanceRule.Tally(records, [Days("2027-02-08", "2027-02-10")]);

        Assert.Equal(new AttendanceTally(4, 3, 1), tally);
        Assert.Equal(75m, tally.Percent);
    }

    [Fact]
    public void BR10_The_percentage_has_two_decimals_half_up_and_none_without_a_class()
    {
        Assert.Equal(66.67m, new AttendanceTally(3, 2, 0).Percent);
        Assert.Equal(3.13m, new AttendanceTally(32, 1, 0).Percent); // 3.125
        Assert.Null(new AttendanceTally(0, 0, 2).Percent);
    }

    [Theory]
    [InlineData(null, AttendanceStandingType.NotApplicable)]
    [InlineData(100.0, AttendanceStandingType.Collegiate)]
    [InlineData(75.0, AttendanceStandingType.Collegiate)]
    [InlineData(74.99, AttendanceStandingType.NonCollegiate)]
    [InlineData(60.0, AttendanceStandingType.NonCollegiate)]
    [InlineData(59.99, AttendanceStandingType.DisCollegiate)]
    [InlineData(0.0, AttendanceStandingType.DisCollegiate)]
    public void BR11_The_thresholds_belong_to_the_better_standing(double? average, AttendanceStandingType standing) =>
        Assert.Equal(standing, AttendanceRule.StandingOf((decimal?)average, 75, 60));

    [Fact]
    public void BR11_The_average_is_the_mean_of_the_courses_with_a_class()
    {
        Assert.Equal(75m, AttendanceRule.Average([100, 50, null]));
        Assert.Equal(83.34m, AttendanceRule.Average([66.67m, 100m])); // 83.335
        Assert.Null(AttendanceRule.Average([null, null]));
    }

    [Theory]
    [InlineData(100, 10)]
    [InlineData(90, 10)]
    [InlineData(89.99, 9)]
    [InlineData(85, 9)]
    [InlineData(84.99, 8)]
    [InlineData(80, 8)]
    [InlineData(75, 7)]
    [InlineData(70, 6)]
    [InlineData(65, 5)]
    [InlineData(60, 4)]
    [InlineData(59.99, 0)]
    [InlineData(0, 0)]
    public void BR12_A_band_starts_at_its_lower_bound(double percent, int marks) => Assert.Equal(marks, AttendanceRule.MarksOf((decimal)percent, Default));

    [Fact]
    public void BR12_Without_a_class_there_are_no_marks() => Assert.Null(AttendanceRule.MarksOf(null, Default));

    [Fact]
    public void BR12_A_scale_covers_every_percentage_and_rises()
    {
        Assert.Null(AttendanceRule.FindScaleProblem(10, Default));
        Problem("more than 0", 0, Default);
        Problem("at most 100", 101, Default);
        Problem("starts at 0%", 10, Default[..^1]);
        Problem("starts at 0%", 10, []);
        Problem("above 100%", 10, [.. Default, new(100.5m, 10)]);
        Problem("between 0 and 9", 9, Default);
        Problem("same percentage", 10, [.. Default, new(60, 4)]);
        Problem("fewer marks", 10, [new(0, 0), new(60, 5), new(70, 4)]);

        static void Problem(string expected, decimal maximum, AttendanceBand[] bands) =>
            Assert.Contains(expected, AttendanceRule.FindScaleProblem(maximum, bands), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2027-02-01", "2027-02-21", null)] // 21 days
    [InlineData("2027-02-01", "2027-02-22", "At most 21 days")]
    [InlineData("2027-02-02", "2027-02-01", "before the first day")]
    [InlineData("2026-12-31", "2027-01-02", "outside the semester")]
    [InlineData("2027-06-30", "2027-07-01", "outside the semester")]
    public void BR10_At_most_three_weeks_of_the_semester_are_excused(string first, string last, string? problem) => AssertExcuse(problem, Days(first, last));

    [Theory]
    [InlineData("2027-04-01", "2027-04-07", null)] // 14 + 7
    [InlineData("2027-04-01", "2027-04-08", "14 are excused already, and these are 8")]
    [InlineData("2027-03-14", "2027-03-15", "excused already")]
    public void BR10_The_days_of_earlier_certificates_count(string first, string last, string? problem) => AssertExcuse(problem, Days(first, last), Days("2027-03-01", "2027-03-14"));

    [Fact]
    public void FRACA12_A_class_is_changed_until_the_third_day_after_the_first_save() =>
        Assert.Equal(Day("2027-03-04"), AttendanceRule.ChangeableUntil(new DateTimeOffset(2027, 3, 1, 23, 59, 0, TimeSpan.FromHours(6))));

    private static void AssertExcuse(string? problem, DayRange days, params DayRange[] approved)
    {
        var found = AttendanceRule.FindExcuseProblem(days, approved, Semester, 3);
        if (problem is null)
            Assert.Null(found);
        else
            Assert.Contains(problem, found, StringComparison.Ordinal);
    }
}
