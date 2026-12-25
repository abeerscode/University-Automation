namespace UA.Facade.DTO.Academics;

public sealed record BatchSearchRequest(int? DepartmentId, int? AdmissionYear, int PageNumber);

/// <summary>One batch in the list.</summary>
/// <param name="YearNo">The year that the batch studies now; null before it starts and after its last semester.</param>
public sealed record BatchListItemDto(
    int Id, string DepartmentCode, string ProgramCode, int AdmissionYear, int? YearNo, int? SemesterNo, int Seats, int SectionCount,
    int CurriculumVersionNo);

/// <summary>A batch with its sections (FR-ACA-06).</summary>
public sealed record BatchDto(
    int Id, string DepartmentCode, string ProgramCode, string ProgramName, int AdmissionYear, int? YearNo, int? SemesterNo, int Seats,
    int CurriculumVersionId, int CurriculumVersionNo, IReadOnlyList<SectionDto> Sections);

/// <param name="RollFrom">First roll placed here at admission; a later move does not change it.</param>
public sealed record SectionDto(string Name, int Capacity, int RollFrom, int RollTo);

/// <summary>What the batch of one program would be, or why it cannot be made.</summary>
/// <param name="IsMade">The program has the batch already; the other values are then those of the batch.</param>
/// <param name="CurriculumVersionNo">Null when no version is approved for the year.</param>
/// <param name="Problem">What must be done first; null when the batch can be made or is made.</param>
/// <param name="Stamp">Sent back to make the batch, so that no other values are fixed than those shown; null when there is none to make.</param>
public sealed record BatchPlanDto(
    string DepartmentCode, string ProgramCode, bool IsMade, int Seats, int SectionCount, int? CurriculumVersionNo, string? Problem, string? Stamp);
