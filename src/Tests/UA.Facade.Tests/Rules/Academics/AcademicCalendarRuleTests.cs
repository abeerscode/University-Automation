using UA.Entities.Academics.Enums;
using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class AcademicCalendarRuleTests
{
    private static readonly CalendarParameters Defaults = new(5, 5, 15, 2, 3, 30);
    private static readonly DayRange Semester = AcademicCalendarRule.Semester(2027, 1);
    private static readonly DateOnly TeachingStart = new(2027, 1, 3);
    private static readonly DateOnly Always = new(2000, 1, 1);

    private static WorkingDays Days(params DayRange[] holidays) =>
        new([new(DayOfWeek.Friday, Always, null), new(DayOfWeek.Saturday, Always, null)], holidays);

    private static DayRange Range(string start, string end) => new(DateOnly.Parse(start, null), DateOnly.Parse(end, null));

    private static DayRange Day(string day) => Range(day, day);

    private static Dictionary<CalendarEventType, DayRange> Complete()
    {
        var dates = AcademicCalendarRule.Registration(Semester, TeachingStart, Days(), Defaults)!.ToDictionary();
        dates[CalendarEventType.Teaching] = Range("2027-01-03", "2027-04-15");
        dates[CalendarEventType.SemesterFeeDue] = Day("2027-01-14");
        dates[CalendarEventType.AttendanceLock] = Day("2027-04-15");
        dates[CalendarEventType.ExamEntryForm] = Range("2027-04-04", "2027-04-11");
        dates[CalendarEventType.LateExamEntryForm] = Range("2027-04-12", "2027-04-18");
        dates[CalendarEventType.ExaminationFeeDue] = Day("2027-04-18");
        dates[CalendarEventType.PreparatoryLeave] = Range("2027-04-16", "2027-04-30");
        dates[CalendarEventType.ExaminationPeriod] = Range("2027-05-02", "2027-05-27");
        dates[CalendarEventType.MakeUpDays] = Range("2027-05-30", "2027-05-31");
        dates[CalendarEventType.ResultDue] = Day("2027-06-30");
        return dates;
    }

    [Fact]
    public void BR02_A_semester_is_half_a_calendar_year()
    {
        Assert.Equal(Range("2027-01-01", "2027-06-30"), Semester);
        Assert.Equal(Range("2027-07-01", "2027-12-31"), AcademicCalendarRule.Semester(2027, 2));
    }

    [Fact]
    public void BR09_Registration_takes_5_working_days_late_registration_the_next_5_and_ends_by_day_15()
    {
        var dates = AcademicCalendarRule.Registration(Semester, TeachingStart, Days(), Defaults)!;

        Assert.Equal(Range("2027-01-03", "2027-01-07"), dates[CalendarEventType.Registration]);
        Assert.Equal(Range("2027-01-10", "2027-01-14"), dates[CalendarEventType.LateRegistration]);
        Assert.Equal(Day("2027-01-21"), dates[CalendarEventType.LastRegistrationDay]);
    }

    [Fact]
    public void BR09_A_holiday_moves_the_registration_dates()
    {
        var dates = AcademicCalendarRule.Registration(Semester, TeachingStart, Days(Day("2027-01-05")), Defaults)!;

        Assert.Equal(Range("2027-01-03", "2027-01-10"), dates[CalendarEventType.Registration]);
        Assert.Equal(Range("2027-01-11", "2027-01-17"), dates[CalendarEventType.LateRegistration]);
        Assert.Equal(Day("2027-01-24"), dates[CalendarEventType.LastRegistrationDay]);
    }

    [Theory]
    [InlineData(0, 5, 15)]
    [InlineData(5, 0, 15)]
    [InlineData(5, 5, 9)]
    [InlineData(5, 5, 400)]
    public void BR09_Impossible_parameters_give_no_dates(int registration, int late, int last) =>
        Assert.Null(AcademicCalendarRule.Registration(Semester, TeachingStart, Days(),
            Defaults with { RegistrationDays = registration, LateRegistrationDays = late, LastRegistrationDay = last }));

    [Theory]
    [InlineData("2027-01-24", "2027-01-24", "2027-01-28", "2027-02-11")] // a working day counts itself (Q-34)
    [InlineData("2027-01-22", "2027-01-24", "2027-01-28", "2027-02-11")] // a Friday does not
    public void BR09_The_registration_is_counted_from_the_start_of_teaching(string teaching, string start, string end, string last)
    {
        var dates = AcademicCalendarRule.Registration(Semester, DateOnly.Parse(teaching, null), Days(), Defaults)!;

        Assert.Equal(Range(start, end), dates[CalendarEventType.Registration]);
        Assert.Equal(Day(last), dates[CalendarEventType.LastRegistrationDay]);
    }

    [Theory]
    [InlineData("2026-12-31")]
    [InlineData("2027-06-20")] // the 15th working day is in July
    [InlineData("2027-07-01")]
    public void BR09_A_start_of_teaching_without_room_in_the_semester_gives_no_dates(string teaching) =>
        Assert.Null(AcademicCalendarRule.Registration(Semester, DateOnly.Parse(teaching, null), Days(), Defaults));

    [Theory]
    [InlineData("2027-05-31", "2027-05-30", "2027-06-01")] // the last day moves on
    [InlineData("2027-05-30", "2027-05-31", "2027-06-01")] // the first one too
    [InlineData("2027-06-01", "2027-05-30", "2027-05-31")] // not a make-up day
    [InlineData("2027-05-28", "2027-05-30", "2027-05-31")] // a Friday before
    public void BR34_A_holiday_on_a_make_up_day_moves_it_to_the_next_working_day(string holiday, string start, string end) =>
        Assert.Equal(Range(start, end), AcademicCalendarRule.KeepMakeUpDays(Range("2027-05-30", "2027-05-31"), Days(), Days(Day(holiday))));

    [Fact]
    public void BR34_Make_up_days_that_start_on_a_weekend_keep_that_start() => // it may have passed already
        Assert.Equal(Range("2027-05-28", "2027-06-01"),
            AcademicCalendarRule.KeepMakeUpDays(Range("2027-05-28", "2027-05-31"), Days(), Days(Day("2027-05-31"))));

    [Fact]
    public void BR34_Calling_the_holiday_off_moves_the_make_up_days_back() =>
        Assert.Equal(Range("2027-05-30", "2027-05-31"),
            AcademicCalendarRule.KeepMakeUpDays(Range("2027-05-30", "2027-06-01"), Days(Day("2027-05-31")), Days()));

    [Fact]
    public void FRACA05_A_complete_calendar_in_order_has_no_problem() =>
        Assert.Empty(AcademicCalendarRule.FindProblems(Semester, Complete(), Days(), Defaults));

    [Fact]
    public void FRACA05_Names_every_missing_date()
    {
        var dates = Complete();
        dates.Remove(CalendarEventType.ResultDue);
        dates.Remove(CalendarEventType.PreparatoryLeave);

        var problem = Assert.Single(AcademicCalendarRule.FindProblems(Semester, dates, Days(), Defaults));
        Assert.Contains("the preparatory leave, the result due date", problem);
    }

    [Theory]
    [InlineData(CalendarEventType.Teaching, "2026-12-31", "2027-04-15", "must lie in the semester")]
    [InlineData(CalendarEventType.Teaching, "2027-01-03", "2027-01-20", "last registration day")]
    [InlineData(CalendarEventType.PreparatoryLeave, "2027-04-15", "2027-04-30", "The preparatory leave must start after teaching")]
    [InlineData(CalendarEventType.PreparatoryLeave, "2027-04-16", "2027-05-02", "The examination period must start after the preparatory leave")]
    [InlineData(CalendarEventType.AttendanceLock, "2027-04-14", "2027-04-14", "attendance lock must not come before teaching ends")]
    [InlineData(CalendarEventType.AttendanceLock, "2027-05-02", "2027-05-02", "The examination period must start after the attendance lock")]
    [InlineData(CalendarEventType.LateExamEntryForm, "2027-04-11", "2027-04-18", "The late exam entry form window must start after")]
    [InlineData(CalendarEventType.LateExamEntryForm, "2027-04-12", "2027-05-02", "The examination period must start after the late exam entry form")]
    [InlineData(CalendarEventType.ExaminationFeeDue, "2027-04-03", "2027-04-03", "before the exam entry form opens")]
    [InlineData(CalendarEventType.MakeUpDays, "2027-05-27", "2027-05-30", "The make-up days must start after the examination period")]
    [InlineData(CalendarEventType.SemesterFeeDue, "2027-01-02", "2027-01-02", "before the registration opens")]
    [InlineData(CalendarEventType.SemesterFeeDue, "2027-07-01", "2027-07-01", "must lie in the semester")]
    public void FRACA05_Refuses_dates_out_of_order(CalendarEventType type, string start, string end, string expected)
    {
        var dates = Complete();
        dates[type] = Range(start, end);

        Assert.Contains(AcademicCalendarRule.FindProblems(Semester, dates, Days(), Defaults), p => p.Contains(expected, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("2027-05-30", "2027-05-30", false)] // 1 working day
    [InlineData("2027-05-30", "2027-05-31", true)]
    [InlineData("2027-05-30", "2027-06-01", true)]
    [InlineData("2027-05-30", "2027-06-02", false)] // 4
    [InlineData("2027-06-03", "2027-06-06", true)] // over a weekend
    public void BR34_Asks_for_2_to_3_make_up_days(string start, string end, bool isFine)
    {
        var dates = Complete();
        dates[CalendarEventType.MakeUpDays] = Range(start, end);

        Assert.Equal(isFine, AcademicCalendarRule.FindProblems(Semester, dates, Days(), Defaults).Count == 0);
    }

    [Theory]
    [InlineData("2027-05-31", false)] // the last make-up day itself
    [InlineData("2027-06-01", true)]
    [InlineData("2027-06-30", true)] // 30 days after 31 May
    [InlineData("2027-07-01", false)]
    public void BR32_Results_are_due_within_30_days_of_the_last_examination(string due, bool isFine)
    {
        var dates = Complete();
        dates[CalendarEventType.ResultDue] = Day(due);

        Assert.Equal(isFine, AcademicCalendarRule.FindProblems(Semester, dates, Days(), Defaults).Count == 0);
    }

    [Fact]
    public void BR32_The_result_date_may_lie_in_the_next_semester()
    {
        var dates = Complete();
        dates[CalendarEventType.MakeUpDays] = Range("2027-06-20", "2027-06-21");
        dates[CalendarEventType.ResultDue] = Day("2027-07-15");

        Assert.Empty(AcademicCalendarRule.FindProblems(Semester, dates, Days(), Defaults));
    }

    [Theory]
    [InlineData("2027-01-09", "2027-01-20", "2027-01-09", "2027-01-25", null)] // only the open end moves
    [InlineData("2027-01-10", "2027-01-20", "2027-01-11", "2027-01-20", null)] // today can still change
    [InlineData("2027-01-09", "2027-01-20", "2027-01-11", "2027-01-20", "has passed")]
    [InlineData("2027-01-11", "2027-01-20", "2027-01-09", "2027-01-20", "cannot move to a day that has passed")]
    [InlineData("2027-01-04", "2027-01-08", "2027-01-04", "2027-01-20", "has passed")]
    public void FRACA05_A_published_date_changes_until_it_has_passed(string oldStart, string oldEnd, string start, string end, string? expected)
    {
        var problem = AcademicCalendarRule.FindPastProblem(
            CalendarEventType.Teaching, Range(oldStart, oldEnd), Range(start, end), new DateOnly(2027, 1, 10));

        if (expected is null)
            Assert.Null(problem);
        else
            Assert.Contains(expected, problem);
    }
}
