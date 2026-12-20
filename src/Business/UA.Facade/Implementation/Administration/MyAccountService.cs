using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Administration;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

/// <summary>Everyone sees only their own account: the ID comes from the session, never from the request (SR-04).</summary>
internal sealed class MyAccountService(
    IRepository<UserAccount> accounts, IRepository<UserRole> userRoles, IRepository<ActingAppointment> appointments,
    ICurrentUser currentUser, IClock clock) : IMyAccountService
{
    public async Task<MyAccountDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
            return null;

        var account = await accounts.Query().AsNoTracking().Where(a => a.Id == userId)
            .Select(a => new { a.UserName, a.DisplayName, a.Email, a.MobileNumber })
            .SingleOrDefaultAsync(cancellationToken);
        if (account is null)
            return null;

        var today = clock.Today;
        var roles = await userRoles.Query().AsNoTracking()
            .Where(role => role.UserAccountId == userId)
            .Where(RoleInForce.On(today))
            .Select(role => new MyRoleDto(role.Role.Name, role.Department == null ? null : role.Department.Code, null, role.EndDate))
            .ToListAsync(cancellationToken);
        roles.AddRange(await appointments.Query().AsNoTracking()
            .Where(appointment => appointment.UserAccountId == userId)
            .Where(ActingAppointmentRule.InForceOn(today))
            .Select(appointment => new MyRoleDto(appointment.Role.Name,
                appointment.Department == null ? null : appointment.Department.Code, appointment.EndDate, null))
            .ToListAsync(cancellationToken));

        return new MyAccountDto(account.UserName, account.DisplayName, account.Email, account.MobileNumber,
            [.. roles.OrderBy(role => role.ActingUntil is not null).ThenBy(role => role.RoleName).ThenBy(role => role.DepartmentCode)]);
    }
}
