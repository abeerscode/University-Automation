namespace UA.Facade.DTO.Administration;

/// <param name="Roles">The roles in force today, the acting ones included, in the order of their names.</param>
public sealed record MyAccountDto(string UserName, string DisplayName, string? Email, string? Mobile, IReadOnlyList<MyRoleDto> Roles);

/// <param name="RoleName">The name of the role, for example "Registrar".</param>
/// <param name="DepartmentCode">The department of the role, when it has one.</param>
/// <param name="ActingUntil">The last day of an acting appointment; null for a role held in the normal way.</param>
/// <param name="Until">The last day of a role held in the normal way, when it has one.</param>
public sealed record MyRoleDto(string RoleName, string? DepartmentCode, DateOnly? ActingUntil, DateOnly? Until);
