namespace UA.Facade.DTO.Faculty;

/// <param name="Duties">The current examination duties and committee seats.</param>
/// <param name="CanSignIn">False when the account is switched off or its last day has passed.</param>
public sealed record ExternalExaminerDto(
    int Id, string RowVersion, string Name, string Designation, string University, string DepartmentName, bool IsActive, string UserName, bool CanSignIn, DateOnly? AccountEndsOn, int Duties);

public sealed record SaveExternalExaminerRequest(string Name, string Designation, string University, string DepartmentName, bool IsActive);
