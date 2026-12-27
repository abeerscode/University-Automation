using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;

namespace UA.Facade.Implementation.Administration;

/// <summary>For the rules on conflicts of interest (BR-43): what somebody holds today or will hold from a later day.</summary>
internal static class RolesOfPerson
{
    /// <summary>The codes of the roles given to the person and of the acting ones; none that has ended or was revoked.</summary>
    public static async Task<List<string>> FindAsync(
        IRepository<UserRole> userRoles, IRepository<ActingAppointment> appointments, int? userId, DateOnly today, CancellationToken cancellationToken)
    {
        var given = await userRoles.Query()
            .Where(r => r.UserAccountId == userId && r.RevokedAt == null && (r.EndDate == null || r.EndDate >= today))
            .Select(r => r.Role.Code).ToListAsync(cancellationToken);
        var acting = await appointments.Query()
            .Where(a => a.UserAccountId == userId && a.RevokedAt == null && a.EndDate >= today)
            .Select(a => a.Role.Code).ToListAsync(cancellationToken);
        return [.. given, .. acting];
    }
}
