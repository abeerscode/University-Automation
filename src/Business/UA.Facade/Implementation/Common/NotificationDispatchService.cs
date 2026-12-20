using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Framework.Options;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Common;

internal sealed class NotificationDispatchService(
    IRepository<NotificationDelivery> deliveries, IUnitOfWork unitOfWork, IEmailSender emailSender, ISmsSender smsSender,
    IVerificationTokenGenerator tokenGenerator, IPasswordHasher passwordHasher, IOptions<SiteOptions> site, IClock clock) : INotificationDispatchService
{
    private const int BatchSize = 50;
    private const int MaxErrorLength = 1000; // sec.NotificationDelivery.LastError
    private static readonly TimeSpan SendingTimeout = TimeSpan.FromMinutes(10);

    /// <summary>FR-SEC-01: a reset link is valid for 30 minutes.</summary>
    private static readonly TimeSpan ResetLinkLifetime = TimeSpan.FromMinutes(30);

    public async Task<int> DispatchDueAsync(CancellationToken cancellationToken = default)
    {
        await FailInterruptedAsync(cancellationToken);

        var now = clock.Now;
        var due = await deliveries.Query().Include(d => d.VerificationToken)
            .Where(d => d.Status == DeliveryStatus.Queued && d.NextAttemptAt <= now)
            .OrderBy(d => d.VerificationTokenId == null) // a person waits for a link or code; a notice to everyone can follow
            .ThenBy(d => d.NextAttemptAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);
        foreach (var delivery in due)
            await DispatchAsync(delivery, cancellationToken);
        return due.Count;
    }

    /// <summary>
    /// A restart during sending leaves it unknown whether the message went out. It is not sent again, because no one
    /// may get the same message twice (NFR-INT-09); the in-app notice is still there.
    /// </summary>
    private async Task FailInterruptedAsync(CancellationToken cancellationToken)
    {
        var limit = clock.Now - SendingTimeout;
        var interrupted = await deliveries.Query()
            .Where(d => d.Status == DeliveryStatus.Sending && d.UpdatedAt < limit)
            .ToListAsync(cancellationToken);
        if (interrupted.Count == 0)
            return;

        foreach (var delivery in interrupted)
            Fail(delivery, "Sending was interrupted, so it is not known whether the message went out.");
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task DispatchAsync(NotificationDelivery delivery, CancellationToken cancellationToken)
    {
        if (delivery.VerificationToken?.UsedAt is not null)
        {
            Fail(delivery, "The link or code was no longer needed.");
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        var body = delivery.VerificationToken is null ? delivery.Body : IssueToken(delivery.VerificationToken, delivery.Body);
        delivery.Status = DeliveryStatus.Sending;
        delivery.AttemptCount++;
        delivery.NextAttemptAt = null;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            delivery.ProviderMessageId = delivery.Channel == NotificationChannel.Email
                ? await emailSender.SendAsync(delivery.Destination, delivery.Subject!, body, cancellationToken)
                : await smsSender.SendAsync(delivery.Destination, body, cancellationToken);
            delivery.Status = DeliveryStatus.Sent;
            delivery.SentAt = clock.Now;
            delivery.LastError = null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            delivery.NextAttemptAt = DeliveryRetrySchedule.NextAttempt(delivery.AttemptCount, clock.Now);
            delivery.Status = delivery.NextAttemptAt is null ? DeliveryStatus.Failed : DeliveryStatus.Queued;
            delivery.LastError = exception.Message.Length > MaxErrorLength ? exception.Message[..MaxErrorLength] : exception.Message;
        }

        // Not cancellable: a message that went out must be recorded as sent.
        await unitOfWork.SaveChangesAsync(CancellationToken.None);
    }

    /// <summary>Makes the secret now, so that the queue never holds a readable one, and returns the finished text.</summary>
    private string IssueToken(VerificationToken token, string body)
    {
        if (token.Purpose == VerificationPurpose.SignIn)
        {
            var code = tokenGenerator.CreateCode();
            token.TokenHash = passwordHasher.Hash(code);
            token.ExpiresAt = clock.Now + SignInCode.Lifetime;
            return MessageTemplate.Render(body, new Dictionary<string, string> { ["Code"] = code });
        }

        if (token.Purpose != VerificationPurpose.PasswordReset)
            throw new NotSupportedException($"Messages with a {token.Purpose} code are not built yet (FR-ADM-02).");

        var secret = tokenGenerator.CreateLinkToken();
        token.TokenHash = tokenGenerator.Hash(secret);
        token.ExpiresAt = clock.Now + ResetLinkLifetime;
        return MessageTemplate.Render(body, new Dictionary<string, string>
        {
            ["Link"] = $"{site.Value.BaseUrl.TrimEnd('/')}/Account/ResetPassword?token={secret}"
        });
    }

    private static void Fail(NotificationDelivery delivery, string error)
    {
        delivery.Status = DeliveryStatus.Failed;
        delivery.NextAttemptAt = null;
        delivery.LastError = error;
    }
}
