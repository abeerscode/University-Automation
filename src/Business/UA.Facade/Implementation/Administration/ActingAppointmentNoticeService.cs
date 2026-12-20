using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Administration;
using UA.Framework.Constants;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class ActingAppointmentNoticeService(
    IRepository<ActingAppointment> appointments, IRepository<UserRole> userRoles, IRepository<UserAccount> accounts,
    INotificationQueue notifications, IUnitOfWork unitOfWork, IClock clock) : IActingAppointmentNoticeService
{
    /// <summary>How long after the end a message is still sent, for example after the site was down.</summary>
    private const int LookBackDays = 7;

    public async Task NotifyAsync(CancellationToken cancellationToken = default)
    {
        var today = clock.Today;
        var since = today.AddDays(-LookBackDays);
        var started = await Detailed().Where(ActingAppointmentRule.InForceOn(today)).ToListAsync(cancellationToken);

        // Revoked before its first day: it never started, so there is nothing to end.
        var recent = await Detailed().Where(a => a.StartDate <= today && a.EndDate >= since && (a.EndDate < today || a.RevokedAt != null))
            .ToListAsync(cancellationToken);
        var ended = recent.Where(a => a.RevokedAt is not { } revokedAt || DateOnly.FromDateTime(revokedAt.DateTime) >= a.StartDate).ToList();
        if (started.Count == 0 && ended.Count == 0)
            return;

        var administratorIds = userRoles.Query().Where(RoleInForce.On(today))
            .Where(r => r.Role.Code == Roles.SystemAdministrator).Select(r => r.UserAccountId);
        var administrators = await accounts.Query().AsNoTracking()
            .Where(a => a.Status == UserAccountStatus.Active && administratorIds.Contains(a.Id)).ToListAsync(cancellationToken);

        foreach (var appointment in started)
            await NotifyAsync(appointment, NotificationEventCodes.ActingAppointmentStarted, administrators, cancellationToken);
        foreach (var appointment in ended)
            await NotifyAsync(appointment, NotificationEventCodes.ActingAppointmentEnded, administrators, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task NotifyAsync(
        ActingAppointment appointment, string eventCode, IEnumerable<UserAccount> administrators, CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, string>
        {
            ["ActingUser"] = appointment.UserAccount.DisplayName,
            ["Role"] = appointment.Department is null ? appointment.Role.Name : $"{appointment.Role.Name}, {appointment.Department.Name}",
            ["StartDate"] = appointment.StartDate.ToString("d MMM yyyy", CultureInfo.InvariantCulture),
            ["EndDate"] = appointment.EndDate.ToString("d MMM yyyy", CultureInfo.InvariantCulture)
        };
        foreach (var recipient in administrators.Append(appointment.UserAccount).DistinctBy(account => account.Id))
            await notifications.EnqueueAsync(recipient, eventCode, $"ActingAppointment:{appointment.Id}", values, cancellationToken: cancellationToken);
    }

    private IQueryable<ActingAppointment> Detailed() => appointments.Query().AsNoTracking()
        .Include(a => a.UserAccount).Include(a => a.Role).Include(a => a.Department);
}
