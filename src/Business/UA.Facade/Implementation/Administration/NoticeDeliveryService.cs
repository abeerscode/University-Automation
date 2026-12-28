using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Faculty;
using UA.Facade.Rules.Students;
using UA.Framework.Constants;
using UA.Framework.Time;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Implementation.Administration;

internal sealed class NoticeDeliveryService(
    IRepository<NoticeVersion> versions, IRepository<UserAccount> accounts, IRepository<UserRole> userRoles,
    IRepository<ActingAppointment> appointments, IRepository<Notification> notifications, IRepository<FacultyMember> teachers,
    IRepository<Student> students,
    INotificationQueue queue, IUnitOfWork unitOfWork, IClock clock) : INoticeDeliveryService
{
    private const int BatchSize = 100;

    /// <summary>How long after the publication a message is still sent, for example after the site was down.</summary>
    private const int LookBackDays = 7;

    public async Task<int> DeliverAsync(CancellationToken cancellationToken = default)
    {
        var recent = await ToDeliver().OrderBy(v => v.PublishedAt).ToListAsync(cancellationToken);
        foreach (var version in recent)
        {
            // The message itself marks who was reached, so a stopped delivery goes on with the others (NFR-INT-09).
            var key = KeyOf(version);
            var recipients = await Recipients(version, key).OrderBy(a => a.Id).Take(BatchSize).ToListAsync(cancellationToken);
            if (recipients.Count == 0)
                continue;

            var values = new Dictionary<string, string> { ["NoticeTitle"] = version.Title, ["NoticeText"] = version.Body };
            foreach (var recipient in recipients)
                await queue.EnqueueAsync(recipient, NotificationEventCodes.NoticePublished, key, values, cancellationToken: cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return recipients.Count;
        }

        return 0;
    }

    public async Task<NoticeDeliveryDto> GetProgressAsync(int versionId, CancellationToken cancellationToken = default)
    {
        var version = await versions.Query().AsNoTracking().SingleAsync(v => v.Id == versionId, cancellationToken);
        var key = KeyOf(version);
        var reached = await notifications.Query()
            .CountAsync(n => n.EventKey == key && n.NotificationEvent.Code == NotificationEventCodes.NoticePublished, cancellationToken);
        if (!await ToDeliver().AnyAsync(v => v.Id == versionId, cancellationToken))
            return new NoticeDeliveryDto(reached, reached, false);

        var remaining = await Recipients(version, key).CountAsync(cancellationToken);
        return new NoticeDeliveryDto(reached, reached + remaining, remaining > 0);
    }

    private IQueryable<NoticeVersion> ToDeliver()
    {
        var since = clock.Now.AddDays(-LookBackDays);
        return versions.Query().AsNoTracking().Where(NoticeRule.ShownOn(clock.Today)).Where(v => v.PublishedAt >= since);
    }

    private static string KeyOf(NoticeVersion version) => $"Notice:{version.NoticeId}:v{version.VersionNo}";

    /// <summary>
    /// The active accounts that the notice is for and that have no message yet. A newer account finds it on the notice page.
    /// A department's people hold a role there, teach there or study there.
    /// </summary>
    private IQueryable<UserAccount> Recipients(NoticeVersion version, string key)
    {
        var publishedAt = version.PublishedAt;
        var reached = notifications.Query()
            .Where(n => n.EventKey == key && n.NotificationEvent.Code == NotificationEventCodes.NoticePublished).Select(n => n.RecipientId);
        var active = accounts.Query().AsNoTracking()
            .Where(a => a.Status == UserAccountStatus.Active && a.CreatedAt <= publishedAt && !reached.Contains(a.Id));
        if (version.DepartmentId is not { } departmentId)
            return active;

        var holders = userRoles.Query().Where(RoleInForce.On(clock.Today)).Where(r => r.DepartmentId == departmentId).Select(r => r.UserAccountId);
        var acting = appointments.Query().Where(ActingAppointmentRule.InForceOn(clock.Today)).Where(a => a.DepartmentId == departmentId)
            .Select(a => a.UserAccountId);
        var teaching = teachers.Query().Where(DepartmentTeachers.Current).Where(t => t.DepartmentId == departmentId)
            .Select(t => t.Employee.UserAccountId);
        var studying = students.Query().Where(DepartmentStudents.Current).Where(s => s.Section.Batch.Program.DepartmentId == departmentId)
            .Select(s => s.UserAccountId);
        return active.Where(a => holders.Contains(a.Id) || acting.Contains(a.Id) || teaching.Contains(a.Id) || studying.Contains(a.Id));
    }
}
