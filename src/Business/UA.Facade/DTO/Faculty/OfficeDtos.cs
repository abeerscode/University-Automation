namespace UA.Facade.DTO.Faculty;

/// <param name="RowVersion">A change names it, so that two windows do not overwrite each other.</param>
public sealed record OfficeDto(int Id, string Code, string Name, bool IsActive, string RowVersion);

/// <param name="Id">Null to add an office.</param>
public sealed record SaveOfficeRequest(int? Id, string? RowVersion, string Code, string Name, bool IsActive);
