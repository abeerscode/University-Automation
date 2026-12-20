using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Rules.Administration;

namespace UA.Facade.Tests.Rules.Administration;

public class RoleAssignmentTests
{
    private static readonly DateOnly Today = new(2027, 1, 10);
    private static readonly Role Registrar = new()
    {
        Id = 1, Name = "Registrar", ScopeType = RoleScopeType.University, GrantedThrough = RoleGrant.Administrator
    };
    private static readonly Role Chairman = new()
    {
        Id = 2, Name = "Department Chairman", ScopeType = RoleScopeType.Department, GrantedThrough = RoleGrant.Administrator
    };

    private static string? Problem(Role role, int? department = null, int startsIn = 0, int? endsIn = null, params UserRole[] existing) =>
        RoleAssignment.FindProblem(role, department, Today.AddDays(startsIn), endsIn is { } days ? Today.AddDays(days) : null, Today, existing);

    [Theory]
    [InlineData(RoleGrant.Account)]
    [InlineData(RoleGrant.Assignment)]
    public void FRSEC04_Only_roles_of_the_administrator_are_given_by_hand(RoleGrant grant) =>
        Assert.Contains("not given by hand", Problem(new Role { GrantedThrough = grant }), StringComparison.Ordinal);

    [Fact]
    public void FRSEC03_Department_is_required_exactly_for_department_roles()
    {
        Assert.Contains("Choose the department", Problem(Chairman), StringComparison.Ordinal);
        Assert.Contains("Leave the department empty", Problem(Registrar, department: 2), StringComparison.Ordinal);
        Assert.Null(Problem(Chairman, department: 2));
        Assert.Null(Problem(Registrar));
    }

    [Fact]
    public void FRSEC04_Dates_start_today_or_later_and_end_after_the_start()
    {
        Assert.Contains("start date has passed", Problem(Registrar, startsIn: -1), StringComparison.Ordinal);
        Assert.Contains("before the start date", Problem(Registrar, startsIn: 5, endsIn: 4), StringComparison.Ordinal);
        Assert.Null(Problem(Registrar, startsIn: 5, endsIn: 5));
    }

    [Theory]
    [InlineData(0, 10, 10, 20, true)] // one shared day
    [InlineData(0, 10, 11, 20, false)]
    [InlineData(0, null, 30, 40, true)]
    [InlineData(20, null, 0, 19, false)]
    [InlineData(20, null, 0, null, true)]
    public void FRSEC04_The_same_role_cannot_be_held_twice_on_a_day(
        int heldFrom, int? heldTo, int startsIn, int? endsIn, bool overlaps)
    {
        var held = new UserRole
        {
            RoleId = 2, DepartmentId = 2, StartDate = Today.AddDays(heldFrom), EndDate = heldTo is { } days ? Today.AddDays(days) : null
        };

        Assert.Equal(overlaps, Problem(Chairman, 2, startsIn, endsIn, held) is not null);
        Assert.Null(Problem(Chairman, 3, startsIn, endsIn, held)); // another department

        held.RevokedAt = DateTimeOffset.UnixEpoch;
        Assert.Null(Problem(Chairman, 2, startsIn, endsIn, held));
    }
}
