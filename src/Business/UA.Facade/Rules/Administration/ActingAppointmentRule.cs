using System.Linq.Expressions;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.Facade.Rules.Administration;

/// <summary>FR-SEC-05: a user holds the Registrar, Controller, Chairman or Accountant role for a date range.</summary>
public static class ActingAppointmentRule
{
    /// <summary>The appointments that give their role on a day. The role ends by itself after the last day.</summary>
    public static Expression<Func<ActingAppointment, bool>> InForceOn(DateOnly date) =>
        appointment => appointment.RevokedAt == null && appointment.StartDate <= date && appointment.EndDate >= date;

    /// <summary>The state of an appointment on a day. Only one that has not ended can be revoked.</summary>
    public static (string State, bool CanBeRevoked) StateOn(DateOnly date, ActingAppointment appointment) =>
        appointment.RevokedAt is not null ? ("Revoked", false)
        : appointment.EndDate < date ? ("Ended", false)
        : appointment.StartDate > date ? ("Upcoming", true)
        : ("In force", true);

    /// <summary>Returns the reason to refuse, or null.</summary>
    /// <param name="role">The role to act in.</param>
    /// <param name="departmentId">The department, for the Chairman.</param>
    /// <param name="start">The first day.</param>
    /// <param name="end">The last day.</param>
    /// <param name="today">The role cannot start in the past: nobody held it then.</param>
    /// <param name="existing">The appointments of the same person.</param>
    public static string? FindProblem(
        Role role, int? departmentId, DateOnly start, DateOnly end, DateOnly today, IEnumerable<ActingAppointment> existing)
    {
        if (!role.CanBeActing)
            return $"Nobody can be acting {role.Name}. Choose Registrar, Controller of Examinations, Department Chairman or Accountant.";
        if (role.ScopeType == RoleScopeType.Department && departmentId is null)
            return $"The role {role.Name} belongs to one department. Choose the department.";
        if (role.ScopeType != RoleScopeType.Department && departmentId is not null)
            return $"The role {role.Name} is not for one department. Leave the department empty.";
        if (start < today)
            return "The first day has passed. Choose today or a later date.";
        if (end < start)
            return "The last day is before the first day. Correct one of them.";
        if (existing.Any(a => a.RoleId == role.Id && a.DepartmentId == departmentId && a.RevokedAt is null
                && a.StartDate <= end && a.EndDate >= start))
            return $"This person is already acting {role.Name} in these dates. Revoke that appointment first, or choose other dates.";
        return null;
    }
}
