using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Options;

namespace UA.Facade.Tests.Services.Common;

public class NotificationTests
{
    private readonly FixedClock _clock = new();
    private readonly List<Notification> _notifications = [];
    private readonly List<NotificationDelivery> _deliveries = [];
    private readonly List<Student> _students = [];
    private readonly IEmailSender _email = Substitute.For<IEmailSender>();
    private readonly ISmsSender _sms = Substitute.For<ISmsSender>();
    private readonly UserAccount _user = new() { Id = 7, DisplayName = "Rahim", Email = "rahim@example.edu", MobileNumber = "01700000000" };
    private readonly NotificationTemplate _smsTemplate =
        new() { Channel = NotificationChannel.Sms, Body = "Open {{Link}}", IsEnabled = true };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<bool> EnqueueAsync(VerificationPurpose? purpose = VerificationPurpose.PasswordReset, string key = "key")
    {
        var resetEvent = new NotificationEvent { Id = 3, Code = "SEC.Test" };
        resetEvent.Templates.Add(new() { Channel = NotificationChannel.InApp, Subject = "Reset", Body = "A link was sent.", IsEnabled = true });
        resetEvent.Templates.Add(new() { Channel = NotificationChannel.Email, Subject = "Reset", Body = "Dear {{RecipientName}}, {{Link}}", IsEnabled = true });
        resetEvent.Templates.Add(_smsTemplate);
        var isSent = await new NotificationQueue(new List<NotificationEvent> { resetEvent }.AsRepository(), _notifications.AsRepository(), _students.AsRepository(), _clock)
            .EnqueueAsync(_user, "SEC.Test", key, new Dictionary<string, string>(), purpose, Token);
        _deliveries.Clear();
        _deliveries.AddRange(_notifications.SelectMany(n => n.Deliveries));
        return isSent;
    }

    private Task<int> DispatchAsync()
    {
        var generator = Substitute.For<IVerificationTokenGenerator>();
        generator.CreateLinkToken().Returns("secret");
        generator.Hash("secret").Returns("hash");
        generator.CreateCode().Returns("012345");
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Hash("012345").Returns("slow hash");
        return new NotificationDispatchService(_deliveries.AsRepository(), Substitute.For<IUnitOfWork>(), _email, _sms, generator, hasher,
            Options.Create(new SiteOptions { BaseUrl = "https://uas.example.edu/" }), _clock).DispatchDueAsync(Token);
    }

    [Fact]
    public async Task SR16_Message_goes_to_each_enabled_channel_with_an_address()
    {
        _smsTemplate.IsEnabled = false;
        await EnqueueAsync();
        Assert.Equal(NotificationChannel.Email, Assert.Single(_deliveries).Channel);

        _smsTemplate.IsEnabled = true;
        _user.Email = null;
        await EnqueueAsync(key: "second");
        Assert.Equal(NotificationChannel.Sms, Assert.Single(_notifications[1].Deliveries).Channel);
    }

    [Theory]
    [InlineData(true, false, true, VerificationPurpose.PasswordReset, false)] // the student may have changed the number, and nobody has checked it
    [InlineData(true, true, true, VerificationPurpose.PasswordReset, true)]
    [InlineData(true, false, false, VerificationPurpose.PasswordReset, true)] // the only way to the first password
    [InlineData(true, false, true, null, true)] // a message without a link
    [InlineData(false, false, true, VerificationPurpose.PasswordReset, true)] // only the System Administrator changes the number of the others
    public async Task FRSTU16_No_password_link_goes_to_a_number_of_a_student_that_is_not_verified(
        bool isStudent, bool isVerified, bool hasEmail, VerificationPurpose? purpose, bool expected)
    {
        _user.MobileVerifiedAt = isVerified ? _clock.Now : null;
        _user.Email = hasEmail ? _user.Email : null;
        if (isStudent)
            _students.Add(new Student { StudentId = "24101041", UserAccountId = _user.Id, EarlierReadmissions = 0, Gender = Gender.Female });

        Assert.True(await EnqueueAsync(purpose));

        Assert.Equal(expected, _deliveries.Exists(d => d.Channel == NotificationChannel.Sms));
    }

    [Fact]
    public async Task NFRINT09_Same_event_is_queued_once_per_recipient()
    {
        await EnqueueAsync();
        await EnqueueAsync();

        Assert.Single(_notifications);
    }

    [Fact]
    public async Task FRSEC01_Link_is_made_when_sent_and_only_its_hash_is_stored()
    {
        await EnqueueAsync();
        Assert.All(_deliveries, d => Assert.Null(d.VerificationToken!.TokenHash));

        Assert.Equal(2, await DispatchAsync());

        await _email.Received(1).SendAsync("rahim@example.edu", "Reset",
            "Dear Rahim, https://uas.example.edu/Account/ResetPassword?token=secret", Token);
        Assert.All(_deliveries, d =>
        {
            Assert.Equal((DeliveryStatus.Sent, _clock.Now), (d.Status, d.SentAt));
            Assert.Equal(("hash", _clock.Now.AddMinutes(30)), (d.VerificationToken!.TokenHash, d.VerificationToken.ExpiresAt));
            Assert.Contains("{{Link}}", d.Body, StringComparison.Ordinal);
        });
        Assert.Equal(0, await DispatchAsync());
    }

    [Fact]
    public async Task FRSEC02_Code_is_made_when_sent_and_works_for_10_minutes()
    {
        _smsTemplate.Body = "Your code is {{Code}}.";
        _user.Email = null;
        await EnqueueAsync(VerificationPurpose.SignIn);

        await DispatchAsync();

        await _sms.Received(1).SendAsync("01700000000", "Your code is 012345.", Token);
        var token = Assert.Single(_deliveries).VerificationToken!;
        Assert.Equal(("slow hash", _clock.Now.AddMinutes(10)), (token.TokenHash, token.ExpiresAt));
    }

    [Fact]
    public async Task FRSEC02_Queue_says_whether_the_message_leaves_the_portal()
    {
        Assert.True(await EnqueueAsync());
        Assert.True(await EnqueueAsync()); // the same event again

        (_user.Email, _user.MobileNumber) = (null, null);
        Assert.False(await EnqueueAsync(key: "second"));
    }

    [Fact]
    public async Task FRSEC01_A_link_is_sent_before_older_messages_without_one()
    {
        for (var id = 1; id <= 50; id++) // a full batch
            _deliveries.Add(new NotificationDelivery { Subject = "New notice", NextAttemptAt = _clock.Now.AddMinutes(-5), Channel = NotificationChannel.Email });
        var link = new NotificationDelivery
        {
            Subject = "Reset", NextAttemptAt = _clock.Now, Channel = NotificationChannel.Email, VerificationTokenId = 1,
            VerificationToken = new VerificationToken { Purpose = VerificationPurpose.PasswordReset }
        };
        _deliveries.Add(link);

        Assert.Equal(50, await DispatchAsync());
        Assert.Equal(DeliveryStatus.Sent, link.Status);
    }

    [Fact]
    public async Task NFRINT07_Failed_message_is_retried_three_times_then_marked_failed()
    {
        _user.MobileNumber = null;
        _email.SendAsync("", "", "", Token).ThrowsAsyncForAnyArgs(new InvalidOperationException("Provider down"));
        await EnqueueAsync();
        var delivery = Assert.Single(_deliveries);

        foreach (var minutes in new[] { 5, 15, 60 })
        {
            await DispatchAsync();
            Assert.Equal((DeliveryStatus.Queued, _clock.Now.AddMinutes(minutes)), (delivery.Status, delivery.NextAttemptAt));
            _clock.Now = _clock.Now.AddMinutes(minutes);
        }

        await DispatchAsync();
        Assert.Equal((DeliveryStatus.Failed, 4, "Provider down"), (delivery.Status, delivery.AttemptCount, delivery.LastError));
        Assert.Null(delivery.NextAttemptAt);
    }

    [Fact]
    public async Task FRSEC01_Link_that_is_void_already_is_not_sent()
    {
        await EnqueueAsync();
        foreach (var delivery in _deliveries)
            delivery.VerificationToken!.UsedAt = _clock.Now;

        await DispatchAsync();

        Assert.All(_deliveries, d => Assert.Equal(DeliveryStatus.Failed, d.Status));
        Assert.Empty(_email.ReceivedCalls());
        Assert.Empty(_sms.ReceivedCalls());
    }

    [Fact]
    public async Task NFRINT09_Message_interrupted_while_sending_is_not_sent_again()
    {
        await EnqueueAsync(purpose: null);
        foreach (var delivery in _deliveries)
            (delivery.Status, delivery.UpdatedAt) = (DeliveryStatus.Sending, _clock.Now.AddMinutes(-11));

        await DispatchAsync();

        Assert.All(_deliveries, d => Assert.Equal(DeliveryStatus.Failed, d.Status));
        Assert.Empty(_email.ReceivedCalls());
    }
}
