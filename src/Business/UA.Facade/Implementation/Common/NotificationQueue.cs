using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Common;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Common;

internal sealed class NotificationQueue(
    IRepository<NotificationEvent> events, IRepository<Notification> notifications, IRepository<Student> students, IClock clock) : INotificationQueue
{
    public async Task<bool> EnqueueAsync(UserAccount recipient, string eventCode, string eventKey,
        IReadOnlyDictionary<string, string> values, VerificationPurpose? tokenPurpose = null,
        CancellationToken cancellationToken = default)
    {
        var notificationEvent = await events.Query().AsNoTracking().Include(e => e.Templates)
            .SingleAsync(e => e.Code == eventCode, cancellationToken);
        var existing = await notifications.Query().AsNoTracking().Include(n => n.Deliveries).SingleOrDefaultAsync(
            n => n.RecipientId == recipient.Id && n.NotificationEventId == notificationEvent.Id && n.EventKey == eventKey, cancellationToken);
        if (existing is not null)
            return existing.Deliveries.Count > 0;

        var allValues = new Dictionary<string, string>(values) { ["RecipientName"] = recipient.DisplayName };
        var inApp = notificationEvent.Templates.Single(t => t.Channel == NotificationChannel.InApp);
        var notification = new Notification
        {
            RecipientId = recipient.Id,
            NotificationEventId = notificationEvent.Id,
            EventKey = eventKey,
            Title = MessageTemplate.RenderTitle(inApp.Subject!, allValues),
            Body = MessageTemplate.Render(inApp.Body, allValues)
        };
        AddDelivery(NotificationChannel.Email, recipient.Email);
        AddDelivery(NotificationChannel.Sms, await MayGoToMobileAsync(recipient, tokenPurpose, cancellationToken) ? recipient.MobileNumber : null);
        await notifications.AddAsync(notification, cancellationToken);
        return notification.Deliveries.Count > 0;

        void AddDelivery(NotificationChannel channel, string? destination)
        {
            var template = notificationEvent.Templates.SingleOrDefault(t => t.Channel == channel && t.IsEnabled);
            if (template is null || string.IsNullOrEmpty(destination))
                return;

            notification.Deliveries.Add(new NotificationDelivery
            {
                Channel = channel,
                Destination = destination,
                Subject = template.Subject is null ? null : MessageTemplate.RenderTitle(template.Subject, allValues),
                Body = MessageTemplate.Render(template.Body, allValues),
                Status = DeliveryStatus.Queued,
                NextAttemptAt = clock.Now,
                VerificationToken = tokenPurpose is null
                    ? null
                    : new VerificationToken { UserAccountId = recipient.Id, Purpose = tokenPurpose.Value, Destination = destination }
            });
        }
    }

    /// <summary>
    /// STU1, open point 9: a student changes the own number, so no link for a new password goes to one that is not verified. With no
    /// email address the number that the office entered is the only way to the first password.
    /// </summary>
    private async Task<bool> MayGoToMobileAsync(UserAccount recipient, VerificationPurpose? tokenPurpose, CancellationToken cancellationToken) =>
        tokenPurpose != VerificationPurpose.PasswordReset || recipient.MobileVerifiedAt is not null || string.IsNullOrEmpty(recipient.Email)
        || !await students.Query().AnyAsync(s => s.UserAccountId == recipient.Id, cancellationToken);
}
