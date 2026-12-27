using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.Rules.Faculty;

namespace UA.Facade.Tests.Rules.Faculty;

public class EmployeeStatusRuleTests
{
    private static readonly DateOnly Today = new(2027, 1, 10);

    /// <summary>Active from 1 January, on leave from 5 January.</summary>
    private readonly List<EmployeeStatusHistory> _rows =
    [
        Row(1, null, EmployeeStatus.Active, new DateOnly(2027, 1, 1)),
        Row(2, EmployeeStatus.Active, EmployeeStatus.OnLeave, new DateOnly(2027, 1, 5))
    ];

    [Fact]
    public void FRFAC09_The_status_in_force_is_the_latest_and_on_the_same_day_the_later_entry()
    {
        _rows.Add(Row(3, EmployeeStatus.OnLeave, EmployeeStatus.Active, new DateOnly(2027, 1, 5)));

        Assert.Equal([1, 2, 3], EmployeeStatusRule.Standing(_rows).Select(r => r.Id));
    }

    [Fact]
    public void BR42_A_corrected_entry_no_longer_counts()
    {
        _rows.Add(Row(3, EmployeeStatus.Active, EmployeeStatus.OnLeave, new DateOnly(2027, 1, 3), correctsId: 2));

        Assert.Equal([1, 3], EmployeeStatusRule.Standing(_rows).Select(r => r.Id));
    }

    [Theory]
    [InlineData(EmployeeStatus.Active, 5, "Back", true)] // the day the present status started
    [InlineData(EmployeeStatus.Left, 10, "Resigned", true)] // today
    [InlineData(EmployeeStatus.OnLeave, 10, "Again", false)] // no change
    [InlineData(EmployeeStatus.Active, 4, "Back", false)] // before the present status
    [InlineData(EmployeeStatus.Active, 11, "Back", false)] // tomorrow
    [InlineData(EmployeeStatus.Active, 10, " ", false)]
    public void FRFAC09_A_change_needs_another_status_a_reason_and_a_date_that_fits(EmployeeStatus status, int day, string reason, bool allowed) =>
        Assert.Equal(allowed, EmployeeStatusRule.FindChangeProblem(_rows, status, new DateOnly(2027, 1, day), reason, Today) is null);

    [Theory]
    [InlineData(2, 1, true)] // the day of the entry before
    [InlineData(2, 10, true)] // today, the last entry
    [InlineData(2, 11, false)]
    [InlineData(2, 5, false)] // the same date
    [InlineData(1, 4, true)]
    [InlineData(1, 5, false)] // would count after the next entry
    public void FRFAC09_A_corrected_date_stays_between_its_neighbours(int id, int day, bool allowed) =>
        Assert.Equal(allowed, EmployeeStatusRule.FindCorrectionProblem(
            _rows, _rows.Single(r => r.Id == id), new DateOnly(2027, 1, day), "Wrong date", Today) is null);

    [Fact]
    public void FRFAC09_An_entry_is_corrected_once_and_not_before_the_status_it_follows()
    {
        Assert.NotNull(EmployeeStatusRule.FindCorrectionProblem(_rows, _rows[1], new DateOnly(2026, 12, 31), "Wrong date", Today));
        Assert.NotNull(EmployeeStatusRule.FindCorrectionProblem(_rows, _rows[1], new DateOnly(2027, 1, 6), "", Today));

        _rows.Add(Row(3, EmployeeStatus.Active, EmployeeStatus.OnLeave, new DateOnly(2027, 1, 3), correctsId: 2));
        Assert.NotNull(EmployeeStatusRule.FindCorrectionProblem(_rows, _rows[1], new DateOnly(2027, 1, 6), "Wrong date", Today));
    }

    [Theory]
    [InlineData(FacultyType.FullTime, false)]
    [InlineData(FacultyType.PartTime, true)]
    [InlineData(FacultyType.Guest, true)]
    public void FRFAC02_Part_time_and_guest_teachers_are_limited(FacultyType type, bool limited) =>
        Assert.Equal(limited, TeacherAccess.IsLimited(type));

    private static EmployeeStatusHistory Row(
        int id, EmployeeStatus? oldStatus, EmployeeStatus newStatus, DateOnly date, int? correctsId = null) =>
        new() { Id = id, OldStatus = oldStatus, NewStatus = newStatus, EffectiveDate = date, CorrectsId = correctsId };
}
