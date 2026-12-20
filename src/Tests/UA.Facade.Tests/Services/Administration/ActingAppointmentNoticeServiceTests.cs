using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class ActingAppointmentNoticeServiceTests
{
    private readonly FixedClock _clock = new();
    private readonly INotificationQueue _notifications = Substitute.For<INotificationQueue>();
    private readonly UserAccount _rahim = new() { Id = 7, DisplayName = "Rahim", Status = UserAccountStatus.Active };
    private readonly List<UserAccount> _accounts;
    private readonly List<ActingAppointment> _appointments = [];
    private readonly ActingAppointmentNoticeService _service;

    public ActingAppointmentNoticeServiceTests()
    {
        _accounts =
        [
            _rahim,
            new UserAccount { Id = 1, Status = UserAccountStatus.Active },
            new UserAccount { Id = 2, Status = UserAccountStatus.Deactivated }
        ];
        var administrator = new Role { Code = Roles.SystemAdministrator };
        var roles = new List<UserRole>
        {
            new() { UserAccountId = 1, Role = administrator, StartDate = _clock.Today },
            new() { UserAccountId = 2, Role = administrator, StartDate = _clock.Today },
            new() { UserAccountId = 7, Role = new Role { Code = Roles.Registrar }, StartDate = _clock.Today }
        };
        _service = new ActingAppointmentNoticeService(
            _appointments.AsRepository(), roles.AsRepository(), _accounts.AsRepository(), _notifications, Substitute.For<IUnitOfWork>(), _clock);
    }

    private void Add(int start, int end, int? revokedDay = null) => _appointments.Add(new ActingAppointment
    {
        Id = _appointments.Count + 1, UserAccount = _rahim, UserAccountId = 7, Role = new Role { Name = "Department Chairman" },
        Department = new Department { Name = "CSE" }, StartDate = _clock.Today.AddDays(start), EndDate = _clock.Today.AddDays(end),
        RevokedAt = revokedDay is { } day ? _clock.Now.AddDays(day) : null
    });

    private async Task<List<string>> SentAsync()
    {
        await _service.NotifyAsync(TestContext.Current.CancellationToken);
        return [.. _notifications.ReceivedCalls().Select(call => call.GetArguments())
            .Select(a => $"{((UserAccount)a[0]!).Id} {a[1]} {a[2]}").Order()];
    }

    [Fact]
    public async Task FRSEC05_The_acting_user_and_the_administrators_hear_of_the_start()
    {
        Add(0, 5);

        Assert.Equal(["1 SEC.ActingAppointmentStarted ActingAppointment:1", "7 SEC.ActingAppointmentStarted ActingAppointment:1"], await SentAsync());
        await _notifications.Received().EnqueueAsync(_rahim, NotificationEventCodes.ActingAppointmentStarted, "ActingAppointment:1",
            Arg.Is<IReadOnlyDictionary<string, string>>(v => v["ActingUser"] == "Rahim" && v["Role"] == "Department Chairman, CSE"
                && v["StartDate"] == "10 Jan 2027" && v["EndDate"] == "15 Jan 2027"), null, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(-5, -1, null)]
    [InlineData(-5, -7, null)]
    [InlineData(-5, 5, 0)]
    public async Task FRSEC05_They_hear_of_the_end_also_after_a_revocation(int start, int end, int? revokedDay)
    {
        Add(Math.Min(start, end), end, revokedDay);

        Assert.Equal(["1 SEC.ActingAppointmentEnded ActingAppointment:1", "7 SEC.ActingAppointmentEnded ActingAppointment:1"], await SentAsync());
    }

    [Fact]
    public async Task FRSEC05_Nothing_is_sent_before_the_start_for_one_that_never_started_or_long_after()
    {
        Add(1, 5);
        Add(0, 5, revokedDay: -1);
        Add(-20, -8);

        Assert.Empty(await SentAsync());
    }
}
