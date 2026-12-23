using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class WorkingDaysTests
{
    private static readonly DateOnly Always = new(2000, 1, 1);

    /// <summary>1 January 2027 is a Friday.</summary>
    private static WorkingDays Days(params DayRange[] holidays) =>
        new([new(DayOfWeek.Friday, Always, null), new(DayOfWeek.Saturday, Always, null)], holidays);

    private static DateOnly Jan(int day) => new(2027, 1, day);

    [Theory]
    [InlineData(1, false)] // Friday
    [InlineData(2, false)] // Saturday
    [InlineData(3, true)]
    [InlineData(5, false)] // the holiday
    [InlineData(6, true)]
    public void BR09_Weekly_and_calendar_holidays_are_no_working_days(int day, bool expected) =>
        Assert.Equal(expected, Days(new DayRange(Jan(5), Jan(5))).IsWorkingDay(Jan(day)));

    [Fact]
    public void BR09_Finds_and_counts_working_days()
    {
        Assert.Equal(Jan(3), Days().Find(Jan(1), 1));
        Assert.Equal(Jan(7), Days().Find(Jan(1), 5));
        Assert.Equal(Jan(10), Days().Find(Jan(1), 6));
        Assert.Equal(5, Days().Count(new DayRange(Jan(1), Jan(9))));
        Assert.Null(Days(new DayRange(Always, new DateOnly(2090, 1, 1))).Find(Jan(1), 1));
    }

    [Fact]
    public void BR09_A_weekly_holiday_counts_only_while_it_holds()
    {
        var days = new WorkingDays([new(DayOfWeek.Saturday, Always, Jan(2))], []);

        Assert.False(days.IsWorkingDay(Jan(2)));
        Assert.True(days.IsWorkingDay(Jan(9)));
    }
}
