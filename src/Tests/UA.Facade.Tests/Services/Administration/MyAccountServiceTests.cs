using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class MyAccountServiceTests
{
    private readonly FixedClock _clock = new();
    private readonly FakeUser _user = new(7);
    private readonly Role _teacher = new() { Id = 1, Code = Roles.Teacher, Name = "Teacher" };
    private readonly Role _registrar = new() { Id = 2, Code = Roles.Registrar, Name = "Registrar" };
    private readonly Department _cse = new() { Id = 3, Code = "CSE" };
    private readonly List<UserAccount> _accounts;
    private readonly List<UserRole> _roles = [];
    private readonly List<ActingAppointment> _appointments = [];

    public MyAccountServiceTests()
    {
        _accounts =
        [
            new() { Id = 7, UserName = "rahim", DisplayName = "Rahim Uddin", Email = "rahim@example.org" },
            new() { Id = 8, UserName = "karim", DisplayName = "Karim" }
        ];
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private MyAccountService Service() =>
        new(_accounts.AsRepository(), _roles.AsRepository(), _appointments.AsRepository(), _user, _clock);

    private UserRole Held(int userId, Role role, int start, int? end = null, bool revoked = false) => new()
    {
        UserAccountId = userId, Role = role, RoleId = role.Id, Department = _cse, DepartmentId = _cse.Id,
        StartDate = _clock.Today.AddDays(start), EndDate = end is null ? null : _clock.Today.AddDays(end.Value),
        RevokedAt = revoked ? _clock.Now : null
    };

    [Fact]
    public async Task A_visitor_has_no_account()
    {
        _user.UserId = null;

        Assert.Null(await Service().GetAsync(Token));
    }

    [Fact]
    public async Task Shows_only_the_own_roles_in_force_today()
    {
        _roles.Add(Held(7, _teacher, start: -10));
        _roles.Add(Held(7, _registrar, start: 1));               // not started
        _roles.Add(Held(7, _registrar, start: -10, end: -1));    // ended
        _roles.Add(Held(7, _registrar, start: -10, revoked: true));
        _roles.Add(Held(8, _registrar, start: -10));              // someone else's

        var account = await Service().GetAsync(Token);

        Assert.NotNull(account);
        Assert.Equal("Rahim Uddin", account.DisplayName);
        Assert.Equal("rahim@example.org", account.Email);
        Assert.Equal([new MyRoleDto("Teacher", "CSE", null, null)], account.Roles);
    }

    [Fact]
    public async Task An_acting_appointment_shows_its_last_day_after_the_normal_roles()
    {
        _roles.Add(Held(7, _teacher, start: -10, end: 30));
        _appointments.Add(new ActingAppointment
        {
            UserAccountId = 7, Role = _registrar, RoleId = 2, StartDate = _clock.Today.AddDays(-2), EndDate = _clock.Today.AddDays(60)
        });
        _appointments.Add(new ActingAppointment
        {
            UserAccountId = 7, Role = _registrar, RoleId = 2, StartDate = _clock.Today.AddDays(-20), EndDate = _clock.Today.AddDays(-1)
        });

        var account = await Service().GetAsync(Token);

        Assert.Equal(
            [new MyRoleDto("Teacher", "CSE", null, _clock.Today.AddDays(30)), new MyRoleDto("Registrar", null, _clock.Today.AddDays(60), null)],
            account!.Roles);
    }
}
