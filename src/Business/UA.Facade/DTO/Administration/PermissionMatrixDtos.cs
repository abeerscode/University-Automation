namespace UA.Facade.DTO.Administration;

public sealed record RoleSummaryDto(string Code, string Name, int AllowedCount);

/// <param name="IsOwnRole">The user holds this role, so they may take an action away but not allow a new one (Q-15).</param>
public sealed record RolePermissionsDto(string RoleCode, string RoleName, bool IsOwnRole, IReadOnlyList<PermissionCellDto> Permissions);

/// <param name="IsFixed">The specification decides this cell; it cannot be changed.</param>
public sealed record PermissionCellDto(string Code, string Name, bool IsExport, bool IsAllowed, bool IsFixed);

/// <param name="Reason">Kept in the audit log with the old and the new value of each action (Q-15).</param>
public sealed record SaveRolePermissionsRequest(string RoleCode, string Reason, IReadOnlyList<PermissionChangeDto> Permissions);

/// <param name="WasAllowed">What the form showed, so that a change made by someone else in the meantime is noticed (SR-12).</param>
public sealed record PermissionChangeDto(string Code, bool WasAllowed, bool IsAllowed);
