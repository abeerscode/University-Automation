namespace UA.Facade.DTO.Common;

public sealed record DepartmentDto(int Id, string Code, string Name);

/// <param name="NeedsDepartment">The role is held in one department.</param>
public sealed record RoleDto(string Code, string Name, bool NeedsDepartment);
