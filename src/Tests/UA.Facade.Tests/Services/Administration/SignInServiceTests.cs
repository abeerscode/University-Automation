using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class SignInServiceTests
{
    private const string Password = "Correct-Horse-1";

    private readonly FixedClock _clock = new();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly List<UserRole> _roles = [];
    private readonly List<ActingAppointment> _appointments = [];
    private readonly UserAccount _account = new()
    {
        Id = 7,
        UserName = "registrar",
        DisplayName = "মুশফিকুর রহমান",
        PasswordHash = "hash",
        Status = UserAccountStatus.Active,
        SecurityStamp = Guid.NewGuid()
    };

    private readonly SignInService _service;

    public SignInServiceTests()
    {
        var parameters = Substitute.For<IConfigurationParameterService>();
        parameters.GetIntAsync(ParameterCodes.LockoutFailedAttempts).ReturnsForAnyArgs(
            call => call.Arg<string>() switch
            {
                ParameterCodes.LockoutFailedAttempts => 5,
                ParameterCodes.LockoutMinutes => 15,
                _ => 30
            });
        _hasher.Verify(Password, "hash").Returns(true);
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<Task>>()());
        _service = new SignInService(
            new List<UserAccount> { _account }.AsRepository(), _roles.AsRepository(), _appointments.AsRepository(), _unitOfWork, parameters, _hasher, _clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<SignInResultDto> SignInAsync(string password = Password, string userName = "registrar") =>
        _service.SignInAsync(new SignInRequest(userName, password), Token);

    private async Task<string> RefusalAsync(string password = Password, string userName = "registrar") =>
        (await Assert.ThrowsAsync<BusinessRuleException>(() => SignInAsync(password, userName))).Message;

    [Fact]
    public async Task FRSEC01_Right_password_signs_in_with_the_roles_in_force()
    {
        _account.FailedSignInCount = 4;
        _roles.AddRange(
        [
            new UserRole { UserAccountId = 7, Role = new Role { Code = Roles.DepartmentChairman }, DepartmentId = 2, StartDate = _clock.Today },
            new UserRole { UserAccountId = 7, Role = new Role { Code = Roles.Registrar }, StartDate = _clock.Today.AddDays(1) },
            new UserRole { UserAccountId = 8, Role = new Role { Code = Roles.Accountant }, StartDate = _clock.Today }
        ]);

        var (user, timeout) = await SignInAsync(userName: " registrar ");

        Assert.Equal((7, "মুশফিকুর রহমান", _account.SecurityStamp), (user.UserId, user.DisplayName, user.SecurityStamp));
        Assert.Equal(new HeldRole(Roles.DepartmentChairman, 2), Assert.Single(user.Roles));
        Assert.Equal(TimeSpan.FromMinutes(30), timeout);
        Assert.Equal((0, _clock.Now), (_account.FailedSignInCount, _account.LastSignInAt));
        await _unitOfWork.Received(1).ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Token);
    }

    [Fact]
    public async Task FRSEC05_An_acting_appointment_adds_its_role_only_on_its_days()
    {
        var registrar = new Role { Code = Roles.Registrar };
        _appointments.AddRange(
        [
            new ActingAppointment { Id = 1, UserAccountId = 7, Role = registrar, StartDate = _clock.Today.AddDays(-3), EndDate = _clock.Today },
            new ActingAppointment { Id = 2, UserAccountId = 7, Role = registrar, StartDate = _clock.Today.AddDays(1), EndDate = _clock.Today.AddDays(2) },
            new ActingAppointment { Id = 3, UserAccountId = 8, Role = registrar, StartDate = _clock.Today, EndDate = _clock.Today }
        ]);

        Assert.Equal(new HeldRole(Roles.Registrar, null, 1), Assert.Single((await SignInAsync()).User.Roles));

        _clock.Now = _clock.Now.AddDays(3);
        Assert.Empty((await SignInAsync()).User.Roles);
    }

    [Fact]
    public async Task FRSEC01_Wrong_password_and_unknown_user_look_the_same()
    {
        var wrongPassword = await RefusalAsync("wrong");
        var unknownUser = await RefusalAsync(userName: "nobody");

        Assert.Equal(wrongPassword, unknownUser);
        Assert.Equal(1, _account.FailedSignInCount);
        _hasher.Received(1).Hash(Password); // the unknown user costs the same time
    }

    [Fact]
    public async Task FRSEC01_Account_locks_at_the_fifth_failure_for_15_minutes()
    {
        for (var i = 0; i < 4; i++)
            Assert.DoesNotContain("locked", await RefusalAsync("wrong"), StringComparison.Ordinal);
        Assert.Contains("Try again after 09:15", await RefusalAsync("wrong"), StringComparison.Ordinal);

        _clock.Now = _clock.Now.AddMinutes(14);
        Assert.Contains("locked", await RefusalAsync(), StringComparison.Ordinal); // even with the right password

        _clock.Now = _clock.Now.AddMinutes(1);
        await SignInAsync();
        Assert.Null(_account.LockedUntil);
    }

    [Fact]
    public async Task FRSEC01_Account_without_a_password_cannot_sign_in()
    {
        _account.PasswordHash = null;

        Assert.Contains("wrong", await RefusalAsync(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(UserAccountStatus.Deactivated, 1)]
    [InlineData(UserAccountStatus.Active, -1)]
    public async Task FRSEC04_Deactivated_or_expired_account_cannot_sign_in(UserAccountStatus status, int expiresInDays)
    {
        _account.Status = status;
        _account.ExpiresOn = _clock.Today.AddDays(expiresInDays);

        Assert.Contains("not active or has expired", await RefusalAsync(), StringComparison.Ordinal);
        Assert.Null(_account.LastSignInAt);
    }

    [Fact]
    public async Task FRSEC01_Session_ends_with_a_new_stamp_or_a_deactivated_account()
    {
        var stamp = _account.SecurityStamp;
        Assert.NotNull(await _service.GetSessionAsync(7, stamp, Token));

        _account.Status = UserAccountStatus.Deactivated;
        Assert.Null(await _service.GetSessionAsync(7, stamp, Token));

        _account.Status = UserAccountStatus.Active;
        _account.SecurityStamp = Guid.NewGuid();
        Assert.Null(await _service.GetSessionAsync(7, stamp, Token));
        Assert.Null(await _service.GetSessionAsync(99, stamp, Token));
    }

    /// <summary>The first save conflicts with another attempt, which does <paramref name="other"/>.</summary>
    private void ConflictOnce(Action other)
    {
        var calls = 0;
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            if (calls++ > 0)
                return call.Arg<Func<Task>>()();
            other();
            return Task.FromException(new ConcurrencyException());
        });
    }

    [Fact]
    public async Task FRSEC01_Double_click_still_signs_in()
    {
        ConflictOnce(() => _account.LastSignInAt = _clock.Now);

        Assert.Equal(7, (await SignInAsync()).User.UserId);
    }

    [Fact]
    public async Task FRSEC01_Parallel_wrong_guesses_are_all_counted()
    {
        ConflictOnce(() => _account.FailedSignInCount = 3);

        await RefusalAsync("wrong");

        Assert.Equal(4, _account.FailedSignInCount);
    }

    [Fact]
    public async Task FRSEC01_Right_password_is_refused_when_a_parallel_guess_locked_the_account()
    {
        ConflictOnce(() => _account.LockedUntil = _clock.Now.AddMinutes(15));

        Assert.Contains("locked", await RefusalAsync(), StringComparison.Ordinal);
        Assert.Null(_account.LastSignInAt);
    }

    [Fact]
    public async Task FRSEC01_An_open_session_follows_the_timeout_configured_now() =>
        Assert.Equal(TimeSpan.FromMinutes(30), await _service.GetSessionTimeoutAsync(Token));
}
