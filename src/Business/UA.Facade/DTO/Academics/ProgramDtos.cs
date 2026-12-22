namespace UA.Facade.DTO.Academics;

/// <summary>One department with its program and the values that FR-ACA-01 names.</summary>
/// <param name="IdCode">The two digits of the student ID (BR-04).</param>
/// <param name="Program">Null while the department has no active program.</param>
/// <param name="Seats">Seats per intake (BR-03), in force today.</param>
/// <param name="Sections">The seats divided by the section size (BR-03).</param>
/// <param name="SemesterCreditsMin">The credit load range of a semester (BR-06).</param>
/// <param name="CollegiateThreshold">The attendance thresholds in percent (BR-11).</param>
/// <param name="CanManage">Whether the user may change the program of this department.</param>
public sealed record DepartmentProgramDto(
    int DepartmentId, string Code, string IdCode, string Name, ProgramDto? Program,
    int Seats, int SectionSize, int Sections,
    decimal SemesterCreditsMin, decimal SemesterCreditsMax, decimal ProgramCreditsMin,
    decimal CollegiateThreshold, decimal DisCollegiateThreshold, bool CanManage);

/// <param name="RowVersion">A change names it, so that two windows do not overwrite each other.</param>
public sealed record ProgramDto(int Id, string Code, string Name, string RowVersion);

/// <summary>Adds the department's program, or changes its code and name.</summary>
/// <param name="ProgramId">Null to add the program of a department that has none.</param>
public sealed record SaveProgramRequest(int DepartmentId, int? ProgramId, string? RowVersion, string Code, string Name);
