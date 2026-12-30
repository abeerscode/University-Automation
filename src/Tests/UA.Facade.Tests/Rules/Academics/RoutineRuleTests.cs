using UA.Entities.Academics.Enums;
using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class RoutineRuleTests
{
    private static readonly WeeklyClass Class = new(1, DayOfWeek.Sunday, new(10, 0), new(11, 0), new(2027, 1, 3), new(2027, 4, 15), 1, 1, 1);
    private static readonly WeeklyClass Other = Class with { Id = 2, FacultyId = 2, RoomId = 2, SectionId = 2 };

    [Fact]
    public void FRACA11_A_teacher_a_room_and_a_section_have_one_class_at_a_time()
    {
        Assert.Equal(ClashKind.None, RoutineRule.FindClash(Class, Other));
        Assert.Equal(ClashKind.Teacher, RoutineRule.FindClash(Class, Other with { FacultyId = 1 }));
        Assert.Equal(ClashKind.Room, RoutineRule.FindClash(Class, Other with { RoomId = 1 }));
        Assert.Equal(ClashKind.Section, RoutineRule.FindClash(Class, Other with { SectionId = 1 }));
        Assert.Equal(ClashKind.Teacher | ClashKind.Room | ClashKind.Section, RoutineRule.FindClash(Class, Class with { Id = 0 }));
    }

    [Fact]
    public void FRACA11_Only_classes_that_overlap_in_time_and_dates_clash()
    {
        var same = Class with { Id = 2 };

        Assert.NotEqual(ClashKind.None, RoutineRule.FindClash(Class, same with { Start = new(10, 59), End = new(12, 29) })); // a sessional period
        Assert.Equal(ClashKind.None, RoutineRule.FindClash(Class, same with { Start = new(11, 0), End = new(12, 0) }));
        Assert.Equal(ClashKind.None, RoutineRule.FindClash(Class, same with { Start = new(9, 0), End = new(10, 0) }));
        Assert.Equal(ClashKind.None, RoutineRule.FindClash(Class, same with { Day = DayOfWeek.Monday }));
        Assert.Equal(ClashKind.None, RoutineRule.FindClash(Class, same with { From = new(2027, 4, 16), To = new(2027, 5, 1) }));
        Assert.NotEqual(ClashKind.None, RoutineRule.FindClash(Class, same with { From = new(2027, 4, 15), To = new(2027, 5, 1) }));
        Assert.Equal(ClashKind.None, RoutineRule.FindClash(Class, Class)); // itself
    }

    [Theory]
    [InlineData("2027-01-20", null, null)]
    [InlineData("2027-01-19", null, "today or later")]
    [InlineData("2027-01-02", null, "outside the teaching period")]
    [InlineData("2027-04-16", null, "outside the teaching period")]
    [InlineData("2027-01-20", "2027-01-20", "recorded already")]
    [InlineData("2027-01-21", "2027-01-20", null)]
    public void FRACA11_A_change_starts_today_or_later_and_after_the_last_recorded_class(string from, string? recorded, string? problem)
    {
        var found = RoutineRule.FindStartProblem(Day(from), Day("2027-01-20"), new DayRange(Day("2027-01-03"), Day("2027-04-15")), recorded is null ? null : Day(recorded));

        if (problem is null)
            Assert.Null(found);
        else
            Assert.Contains(problem, found, StringComparison.Ordinal);

        static DateOnly Day(string date) => DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture);
    }

    [Fact]
    public void BR06_A_theory_class_has_60_minutes_and_a_sessional_one_90()
    {
        Assert.Equal((60, 90), (ClassPeriodRule.MinutesOf(ClassPeriodType.Theory), ClassPeriodRule.MinutesOf(ClassPeriodType.Sessional)));
        Assert.Equal((ClassPeriodType.Theory, ClassPeriodType.Sessional), (RoutineRule.PeriodsOf(CourseType.Theory), RoutineRule.PeriodsOf(CourseType.Sessional)));
        Assert.Equal([CourseType.Theory, CourseType.Sessional], Enum.GetValues<CourseType>().Where(RoutineRule.HasClasses));
    }

    [Theory]
    [InlineData(ClassPeriodType.Theory, null, 9, 10, 11)]
    [InlineData(ClassPeriodType.Sessional, "overlap: each has 90 minutes", 9, 10)]
    [InlineData(ClassPeriodType.Theory, "after midnight", 9, 23)]
    [InlineData(ClassPeriodType.Theory, "overlap", 9, 9)]
    [InlineData(ClassPeriodType.Theory, "at least one")]
    public void BR06_The_periods_of_one_type_do_not_overlap(ClassPeriodType type, string? problem, params int[] hours)
    {
        var found = ClassPeriodRule.FindProblem(type, [.. hours.Select(h => new TimeOnly(h, 0))]);

        if (problem is null)
            Assert.Null(found);
        else
            Assert.Contains(problem, found, StringComparison.Ordinal);
    }
}
