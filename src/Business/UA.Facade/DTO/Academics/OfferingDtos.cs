namespace UA.Facade.DTO.Academics;

/// <param name="IsOpen">Its offerings can still change: the semester is not over.</param>
public sealed record OfferingTermDto(int Id, int CalendarYear, int SemesterNo, bool IsPresent, bool IsOpen);

/// <param name="Text">A part of the course code or title.</param>
/// <param name="Status">Active or Cancelled; null for both.</param>
public sealed record OfferingSearchRequest(int TermId, int? DepartmentId, int? AdmissionYear, string? Text, string? Status, int PageNumber);

/// <param name="CanChange">The user may cancel it or set it active again.</param>
public sealed record OfferingListItemDto(
    int Id, string CourseCode, string Title, decimal Credits, string CourseType, string ProgramCode, int AdmissionYear, string SectionName, string Status,
    bool CanChange, string RowVersion);

/// <summary>A course taught to one section in one semester (FR-ACA-07).</summary>
/// <param name="YearNo">Where the curriculum places the course; another semester when the department added it by hand.</param>
/// <param name="CanChange">The user may cancel it or set it active again.</param>
public sealed record OfferingDto(
    int Id, int TermId, int CalendarYear, int TermSemesterNo, string CourseCode, string Title, decimal Credits, string CourseType, int YearNo,
    int SemesterNo, string ProgramCode, int AdmissionYear, string SectionName, string MarkSchemeName, int MarkSchemeVersionNo,
    IReadOnlyList<OfferingComponentDto> Components, string Status, string? CancellationReason, bool CanChange, string RowVersion);

public sealed record OfferingComponentDto(string Type, decimal MaxMarks);

/// <summary>What the generation would add for one batch.</summary>
/// <param name="Existing">Offerings of these courses that are there already, also the cancelled ones: they stay as they are.</param>
/// <param name="Problem">Why nothing can be added; null otherwise.</param>
public sealed record OfferingPlanDto(
    string DepartmentCode, string ProgramCode, int AdmissionYear, int YearNo, int SemesterNo, int Sections, int Courses, int Existing, int ToAdd,
    string? Problem);

/// <summary>What can be added by hand.</summary>
/// <param name="Courses">The courses of the batch's curriculum without an offering for the section; empty until a section is chosen.</param>
public sealed record OfferingOptionsDto(IReadOnlyList<OptionDto> Sections, IReadOnlyList<OptionDto> Courses);
