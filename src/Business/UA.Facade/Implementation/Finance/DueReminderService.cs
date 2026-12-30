using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Finance;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Finance;
using UA.Framework.Constants;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

/// <summary>Section 12.2: "due date in 3 days". The key of the message keeps a second run from repeating it (NFR-INT-09).</summary>
internal sealed class DueReminderService(IRepository<Due> dues, IRepository<Notification> sent, INotificationQueue notifications, IClock clock, IUnitOfWork unitOfWork) : IDueReminderService
{
    public async Task<int> RemindAsync(CancellationToken cancellationToken = default)
    {
        var (today, last) = (clock.Today, clock.Today.AddDays(DueRule.RemindDaysBefore));
        var near = await dues.Query().Include(d => d.FeeType).Include(d => d.LedgerAccount).ThenInclude(a => a.Student!).ThenInclude(s => s.UserAccount)
            .Where(d => d.Status == DueStatus.Open && d.DueDate >= today && d.DueDate <= last && d.LedgerAccount.StudentId != null).OrderBy(d => d.Id).ToListAsync(cancellationToken);
        // The queue ignores a message that exists; only new ones are counted.
        var since = clock.Now.AddDays(-DueRule.RemindDaysBefore - 1);
        var known = (await sent.Query().Where(n => n.NotificationEvent.Code == NotificationEventCodes.DueDateNear && n.CreatedAt >= since).Select(n => n.EventKey).ToListAsync(cancellationToken)).ToHashSet();
        var told = 0;
        foreach (var due in near)
        {
            var key = string.Create(CultureInfo.InvariantCulture, $"DueDateNear:{due.Id}:{due.DueDate:yyyyMMdd}");
            if (known.Contains(key))
                continue;
            await notifications.EnqueueAsync(due.LedgerAccount.Student!.UserAccount, NotificationEventCodes.DueDateNear, key,
                new Dictionary<string, string> { ["FeeType"] = due.FeeType.Name, ["Deadline"] = DateText.Show(due.DueDate) }, cancellationToken: cancellationToken);
            told++;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return told;
    }
}
