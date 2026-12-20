using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Rules.Administration;

namespace UA.Facade.Tests.Rules.Administration;

public class ActingAppointmentRuleTests
{
    private static readonly DateOnly Today = new(2027, 1, 10);
    private static readonly Role Registrar = new() { Id = 1, Name = "Registrar", CanBeActing = true, ScopeType = RoleScopeType.University };
    private static readonly Role Chairman = new() { Id = 5, Name = "Chairman", CanBeActing = true, ScopeType = RoleScopeType.Department };

    private static string? Problem(Role role, int? departmentId, int start, int end, params ActingAppointment[] existing) =>
        ActingAppointmentRule.FindProblem(role, departmentId, Today.AddDays(start), Today.AddDays(end), Today, existing);

    private static ActingAppointment Appointment(int start, int end, bool isRevoked = false) => new()
    {
        RoleId = 1, StartDate = Today.AddDays(start), EndDate = Today.AddDays(end),
        RevokedAt = isRevoked ? DateTimeOffset.UnixEpoch : null
    };

    [Fact]
    public void FRSEC05_From_today_for_one_day_or_longer_is_allowed()
    {
        Assert.Null(Problem(Registrar, null, 0, 0));
        Assert.Null(Problem(Chairman, 2, 5, 30));
    }

    [Fact]
    public void FRSEC05_Only_the_four_offices_have_acting_officers() =>
        Assert.StartsWith("Nobody can be acting Teacher", Problem(new Role { Name = "Teacher" }, null, 0, 1), StringComparison.Ordinal);

    [Fact]
    public void FRSEC05_Only_the_chairman_has_a_department()
    {
        Assert.Contains("Choose the department", Problem(Chairman, null, 0, 1), StringComparison.Ordinal);
        Assert.Contains("Leave the department empty", Problem(Registrar, 2, 0, 1), StringComparison.Ordinal);
    }

    [Fact]
    public void FRSEC05_The_dates_are_in_order_and_not_in_the_past()
    {
        Assert.Contains("first day has passed", Problem(Registrar, null, -1, 5), StringComparison.Ordinal);
        Assert.Contains("before the first day", Problem(Registrar, null, 5, 4), StringComparison.Ordinal);
    }

    [Fact]
    public void FRSEC05_The_same_role_is_not_given_twice_for_one_day()
    {
        Assert.Contains("already acting", Problem(Registrar, null, 3, 5, Appointment(0, 3)), StringComparison.Ordinal);
        Assert.Contains("already acting", Problem(Registrar, null, 0, 3, Appointment(3, 9)), StringComparison.Ordinal);
        Assert.Null(Problem(Registrar, null, 4, 5, Appointment(0, 3)));
        Assert.Null(Problem(Registrar, null, 0, 3, Appointment(0, 3, isRevoked: true)));
        Assert.Null(Problem(Chairman, 2, 0, 3, Appointment(0, 3)));
    }

    [Theory]
    [InlineData(1, 5, false, "Upcoming", true)]
    [InlineData(-5, 0, false, "In force", true)]
    [InlineData(-5, -1, false, "Ended", false)]
    [InlineData(-5, 5, true, "Revoked", false)]
    public void FRSEC05_Only_an_appointment_that_has_not_ended_can_be_revoked(
        int start, int end, bool isRevoked, string state, bool canBeRevoked) =>
        Assert.Equal((state, canBeRevoked), ActingAppointmentRule.StateOn(Today, Appointment(start, end, isRevoked)));

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(-5, 0, true)]
    [InlineData(1, 5, false)]
    [InlineData(-5, -1, false)]
    public void FRSEC05_The_role_is_in_force_from_the_first_to_the_last_day(int start, int end, bool isInForce)
    {
        Assert.Equal(isInForce, ActingAppointmentRule.InForceOn(Today).Compile()(Appointment(start, end)));
        Assert.False(ActingAppointmentRule.InForceOn(Today).Compile()(Appointment(start, end, isRevoked: true)));
    }
}
