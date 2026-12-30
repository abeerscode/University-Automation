using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Examinations;
using UA.Entities.Faculty;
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
    private readonly List<VerificationToken> _tokens = [];
    private readonly INotificationQueue _notifications = Substitute.For<INotificationQueue>();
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
                ParameterCodes.SessionLimitHours => 8,
                _ => 30
            });
        _hasher.Verify(Password, "hash").Returns(true);
        _hasher.Verify("123456", "code hash").Returns(true);
        _notifications.EnqueueAsync(_account, NotificationEventCodes.VerificationCode, Arg.Any<string>(),
            Arg.Any<IReadOnlyDictionary<string, string>>(), VerificationPurpose.SignIn, Arg.Any<CancellationToken>()).Returns(true);
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<Task>>()());
        _service = new SignInService(
            new List<UserAccount> { _account }.AsRepository(), _roles.AsRepository(), _appointments.AsRepository(),
            new AssignedRoles(new List<MentorAssignment>().AsRepository(), new List<ExamCommitteeMember>().AsRepository(), new List<ExamDuty>().AsRepository(), new List<Role>().AsRepository()),
            _tokens.AsRepository(), _unitOfWork, parameters, _notifications, _hasher, _clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<SignInResultDto> SignInAsync(string password = Password, string userName = "registrar") =>
        (await _service.SignInAsync(new SignInRequest(userName, password), Token)).SignedIn!;

    private static Role MfaRole => new() { Code = Roles.Registrar, RequiresMfa = true };

    /// <summary>Gives the right password as a Registrar, for whom a code is then in force.</summary>
    private async Task<PendingSignInDto> StartCodeStepAsync()
    {
        _roles.Add(new UserRole { UserAccountId = 7, Role = MfaRole, StartDate = _clock.Today });
        var step = await _service.SignInAsync(new SignInRequest("registrar", Password), Token);
        Assert.Null(step.SignedIn);
        AddCode();
        return step.Pending!;
    }

    private VerificationToken AddCode()
    {
        var code = new VerificationToken
        {
            UserAccountId = 7, Purpose = VerificationPurpose.SignIn, TokenHash = "code hash", ExpiresAt = _clock.Now.AddMinutes(10)
        };
        _tokens.Add(code);
        return code;
    }

    private async Task<string> CodeRefusalAsync(PendingSignInDto pending, string code = "123456") =>
        (await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ConfirmCodeAsync(pending, code, Token))).Message;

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
        Assert.NotNull(await _service.GetSessionAsync(7, stamp, false, _clock.Now, Token));

        _account.Status = UserAccountStatus.Deactivated;
        Assert.Null(await _service.GetSessionAsync(7, stamp, false, _clock.Now, Token));

        _account.Status = UserAccountStatus.Active;
        _account.SecurityStamp = Guid.NewGuid();
        Assert.Null(await _service.GetSessionAsync(7, stamp, false, _clock.Now, Token));
        Assert.Null(await _service.GetSessionAsync(99, stamp, false, _clock.Now, Token));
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
    public async Task FRSEC01_Session_ends_at_the_limit_after_the_sign_in_even_when_active()
    {
        var signedInAt = _clock.Now;
        _clock.Now = signedInAt.AddHours(7).AddMinutes(50);
        Assert.NotNull(await _service.GetSessionAsync(7, _account.SecurityStamp, false, signedInAt, Token));
        Assert.Equal(signedInAt.AddHours(8), await _service.GetSessionEndAsync(signedInAt, Token));

        _clock.Now = signedInAt.AddHours(8);
        Assert.Null(await _service.GetSessionAsync(7, _account.SecurityStamp, false, signedInAt, Token));
    }

    [Fact]
    public async Task FRSEC01_An_open_session_follows_the_timeout_configured_now() =>
        Assert.Equal(TimeSpan.FromMinutes(30), await _service.GetSessionTimeoutAsync(Token));

    [Fact]
    public async Task FRSEC02_A_privileged_role_signs_in_only_after_the_code()
    {
        _account.FailedSignInCount = 2;
        var pending = await StartCodeStepAsync();

        Assert.Equal(new PendingSignInDto(7, _account.SecurityStamp), pending);
        Assert.Equal((2, null), (_account.FailedSignInCount, _account.LastSignInAt)); // the password alone resets nothing

        var (user, timeout) = await _service.ConfirmCodeAsync(pending, " 123 456 ", Token);

        Assert.True(user.CodeConfirmed);
        Assert.Equal((Roles.Registrar, TimeSpan.FromMinutes(30)), (Assert.Single(user.Roles).Role, timeout));
        Assert.Equal((0, _clock.Now), (_account.FailedSignInCount, _account.LastSignInAt));
        Assert.Contains("No code is in force", await CodeRefusalAsync(pending), StringComparison.Ordinal); // a code works once
    }

    [Fact]
    public async Task FRSEC02_An_acting_appointment_to_a_privileged_role_needs_the_code_too()
    {
        _appointments.Add(new ActingAppointment { Id = 1, UserAccountId = 7, Role = MfaRole, StartDate = _clock.Today, EndDate = _clock.Today });

        Assert.NotNull((await _service.SignInAsync(new SignInRequest("registrar", Password), Token)).Pending);
    }

    [Fact]
    public async Task FRSEC02_A_wrong_password_sends_no_code()
    {
        _roles.Add(new UserRole { UserAccountId = 7, Role = MfaRole, StartDate = _clock.Today });

        await RefusalAsync("wrong");

        Assert.Empty(_notifications.ReceivedCalls());
    }

    [Fact]
    public async Task FRSEC02_Without_an_address_for_the_code_the_sign_in_is_refused()
    {
        _notifications.EnqueueAsync(_account, "", "", new Dictionary<string, string>(), null, Token).ReturnsForAnyArgs(false);
        _roles.Add(new UserRole { UserAccountId = 7, Role = MfaRole, StartDate = _clock.Today });

        Assert.Contains("no email address or mobile number", await RefusalAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRSEC02_Wrong_codes_lock_the_account_even_across_new_codes()
    {
        var pending = await StartCodeStepAsync();
        for (var i = 0; i < 3; i++)
            Assert.Contains("This code is wrong", await CodeRefusalAsync(pending, "000000"), StringComparison.Ordinal);
        Assert.Equal(3, _tokens[0].AttemptCount);

        await _service.SignInAsync(new SignInRequest("registrar", Password), Token); // the password again gives no new tries
        Assert.Equal(_clock.Now, _tokens[0].UsedAt);
        AddCode();
        await CodeRefusalAsync(pending, "000000");
        Assert.Contains("locked", await CodeRefusalAsync(pending, "000000"), StringComparison.Ordinal);
        Assert.Contains("locked", await CodeRefusalAsync(pending), StringComparison.Ordinal);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SendNewCodeAsync(pending, Token));
    }

    [Fact]
    public async Task FRSEC02_A_code_of_another_person_or_purpose_does_not_count()
    {
        var pending = await StartCodeStepAsync();
        _tokens[0].UserAccountId = 8;
        Assert.Contains("No code is in force", await CodeRefusalAsync(pending), StringComparison.Ordinal);

        _tokens[0].UserAccountId = 7;
        _tokens[0].Purpose = VerificationPurpose.MobileVerification;
        Assert.Contains("No code is in force", await CodeRefusalAsync(pending), StringComparison.Ordinal);
        Assert.Equal(0, _account.FailedSignInCount);
    }

    [Fact]
    public async Task FRSEC02_A_new_code_replaces_the_earlier_one()
    {
        var pending = await StartCodeStepAsync();
        _notifications.ClearReceivedCalls();

        await _service.SendNewCodeAsync(pending, Token);

        Assert.Equal(_clock.Now, _tokens[0].UsedAt);
        Assert.Single(_notifications.ReceivedCalls());
    }

    [Fact]
    public async Task FRSEC02_A_changed_or_deactivated_account_starts_again()
    {
        var pending = await StartCodeStepAsync();
        _account.Status = UserAccountStatus.Deactivated;
        Assert.Contains("sign in again", await CodeRefusalAsync(pending), StringComparison.Ordinal);

        _account.Status = UserAccountStatus.Active;
        _account.SecurityStamp = Guid.NewGuid();
        Assert.Contains("sign in again", await CodeRefusalAsync(pending), StringComparison.Ordinal);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SendNewCodeAsync(pending, Token));
    }

    [Fact]
    public async Task FRSEC02_A_session_without_a_code_ends_when_a_privileged_role_starts()
    {
        var stamp = _account.SecurityStamp;
        Assert.NotNull(await _service.GetSessionAsync(7, stamp, false, _clock.Now, Token));

        _appointments.Add(new ActingAppointment { Id = 1, UserAccountId = 7, Role = MfaRole, StartDate = _clock.Today, EndDate = _clock.Today });

        Assert.Null(await _service.GetSessionAsync(7, stamp, false, _clock.Now, Token));
        Assert.True((await _service.GetSessionAsync(7, stamp, true, _clock.Now, Token))!.CodeConfirmed);
    }

    [Fact]
    public async Task FRSEC02_Parallel_wrong_codes_are_all_counted()
    {
        var pending = await StartCodeStepAsync();
        ConflictOnce(() => (_account.FailedSignInCount, _tokens[0].AttemptCount) = (1, 1));

        await CodeRefusalAsync(pending, "000000");

        Assert.Equal((2, 2), (_account.FailedSignInCount, _tokens[0].AttemptCount));
    }

    [Fact]
    public async Task FRSEC02_The_same_code_sent_twice_at_once_signs_in_only_once()
    {
        var pending = await StartCodeStepAsync();
        ConflictOnce(() => _tokens[0].UsedAt = _clock.Now);

        Assert.Contains("No code is in force", await CodeRefusalAsync(pending), StringComparison.Ordinal);
        Assert.Null(_account.LastSignInAt);
    }

    [Fact]
    public async Task FRSEC02_A_password_changed_while_the_code_is_confirmed_still_ends_the_session()
    {
        var pending = await StartCodeStepAsync();
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>()).Returns(async call =>
        {
            await call.Arg<Func<Task>>()();
            _account.SecurityStamp = Guid.NewGuid(); // right after the commit
        });

        var (user, _) = await _service.ConfirmCodeAsync(pending, "123456", Token);

        Assert.Null(await _service.GetSessionAsync(7, user.SecurityStamp, true, _clock.Now, Token));
    }
}
