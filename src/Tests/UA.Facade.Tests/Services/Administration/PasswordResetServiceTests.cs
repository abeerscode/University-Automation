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

public class PasswordResetServiceTests
{
    private readonly FixedClock _clock = new();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly INotificationQueue _notifications = Substitute.For<INotificationQueue>();
    private readonly List<VerificationToken> _tokens = [];
    private readonly Guid _oldStamp = Guid.NewGuid();
    private readonly UserAccount _account;
    private readonly VerificationToken _token;
    private readonly AuditContext _auditContext = new();
    private readonly PasswordResetService _service;

    public PasswordResetServiceTests()
    {
        _account = new UserAccount
        {
            Id = 7, UserName = "registrar", PasswordHash = "old", Status = UserAccountStatus.Active, SecurityStamp = _oldStamp
        };
        _token = new VerificationToken
        {
            Id = 1, UserAccountId = 7, UserAccount = _account, Purpose = VerificationPurpose.PasswordReset,
            TokenHash = "hash of secret", ExpiresAt = _clock.Now.AddMinutes(30)
        };
        _tokens.Add(_token);

        var generator = Substitute.For<IVerificationTokenGenerator>();
        generator.Hash(Arg.Any<string>()).Returns(call => "hash of " + call.Arg<string>());
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Hash("Correct-Horse-1").Returns("new");
        _service = new PasswordResetService(
            new List<UserAccount> { _account }.AsRepository(), _tokens.AsRepository(), _unitOfWork, _notifications, generator, hasher,
            _auditContext, _clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task ResetAsync(string token = "secret", string password = "Correct-Horse-1") =>
        _service.ResetAsync(new ResetPasswordRequest(token, password), Token);

    [Fact]
    public async Task FRSEC07_Audit_log_names_the_person_who_used_the_link()
    {
        await ResetAsync();

        Assert.Equal(7, _auditContext.UserId);
    }

    [Fact]
    public async Task FRSEC01_Request_queues_a_link_for_a_usable_account()
    {
        await _service.RequestAsync(" registrar ", Token);

        await _notifications.Received(1).EnqueueAsync(_account, NotificationEventCodes.PasswordResetRequested,
            Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, string>>(), VerificationPurpose.PasswordReset, Token);
        await _unitOfWork.Received(1).SaveChangesAsync(Token);
    }

    [Theory]
    [InlineData("nobody", UserAccountStatus.Active)]
    [InlineData("registrar", UserAccountStatus.Deactivated)]
    [InlineData("registrar", UserAccountStatus.PendingVerification)]
    public async Task FRSEC01_Request_for_an_unknown_or_unusable_account_is_silent(string userName, UserAccountStatus status)
    {
        _account.Status = status;

        await _service.RequestAsync(userName, Token);

        Assert.Empty(_notifications.ReceivedCalls());
        Assert.Empty(_unitOfWork.ReceivedCalls());
    }

    [Fact]
    public async Task FRSEC01_Reset_sets_the_password_ends_sessions_and_voids_every_link()
    {
        var waiting = new VerificationToken { Id = 2, UserAccountId = 7, Purpose = VerificationPurpose.PasswordReset };
        var signInCode = new VerificationToken { Id = 3, UserAccountId = 7, Purpose = VerificationPurpose.SignIn };
        _tokens.AddRange([waiting, signInCode]);

        await ResetAsync();

        Assert.Equal(("new", _clock.Now), (_account.PasswordHash, _account.PasswordChangedAt));
        Assert.NotEqual(_oldStamp, _account.SecurityStamp);
        Assert.Equal((_clock.Now, _clock.Now), (_token.UsedAt, waiting.UsedAt));
        Assert.Equal(_clock.Now, signInCode.UsedAt);
        await _unitOfWork.Received(1).SaveChangesAsync(Token);

        await Assert.ThrowsAsync<BusinessRuleException>(() => ResetAsync()); // a link works once
    }

    [Theory]
    [InlineData("secret", 30, VerificationPurpose.PasswordReset)]
    [InlineData("other", 0, VerificationPurpose.PasswordReset)]
    [InlineData("secret", 0, VerificationPurpose.SignIn)]
    public async Task FRSEC01_Expired_unknown_or_foreign_link_is_refused(string token, int minutesLater, VerificationPurpose purpose)
    {
        _token.Purpose = purpose;
        _clock.Now = _clock.Now.AddMinutes(minutesLater);

        var refusal = await Assert.ThrowsAsync<BusinessRuleException>(() => ResetAsync(token));

        Assert.Contains("not valid any more", refusal.Message, StringComparison.Ordinal);
        Assert.Equal("old", _account.PasswordHash);
    }

    [Fact]
    public async Task FRSEC01_Weak_password_is_refused_and_the_link_still_works()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => ResetAsync(password: "weak"));
        Assert.Null(_token.UsedAt);

        _clock.Now = _clock.Now.AddMinutes(29);
        await ResetAsync();
    }
}
