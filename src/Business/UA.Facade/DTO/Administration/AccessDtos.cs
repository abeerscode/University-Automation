namespace UA.Facade.DTO.Administration;

/// <summary>How far an allowed action reaches.</summary>
/// <param name="IsUniversityWide">All departments, and what belongs to none.</param>
/// <param name="DepartmentIds">The departments otherwise. Empty for a role that reaches only own or assigned records.</param>
/// <param name="Roles">The roles that allow the action.</param>
public sealed record AccessScopeDto(
    bool IsUniversityWide, IReadOnlyCollection<int> DepartmentIds, IReadOnlyCollection<string> Roles);
