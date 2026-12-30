using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Facade.DTO.Faculty;

/// <param name="OnlyWithoutTeacher">Only offerings without a teacher who is active (UI-30).</param>
public sealed record OfferingTeacherSearchRequest(int TermId, int? DepartmentId, int? AdmissionYear, string? Text, bool OnlyWithoutTeacher, int PageNumber);

/// <param name="Teachers">The current teachers; "(on leave)" or "(left)" follows the name of one who is not active.</param>
/// <param name="NeedsTeacher">Nobody teaches it, or one of its teachers is not active any more.</param>
public sealed record OfferingTeacherListItemDto(
    int OfferingId, string CourseCode, string Title, string ProgramCode, int AdmissionYear, string SectionName, IReadOnlyList<string> Teachers, bool NeedsTeacher);

public sealed record OfferingTeacherListDto(PagedResult<OfferingTeacherListItemDto> Page, int WithoutTeacher);

/// <summary>The teachers of one offering (FR-FAC-05, FR-FAC-09).</summary>
/// <param name="Parts">What two or more teachers divide; empty for a project, an internship or a viva voce course.</param>
/// <param name="IsDivisionOpen">A shared offering whose division misses a part, for example after a new mark scheme version.</param>
/// <param name="CanChange">The user may assign, divide, replace and end.</param>
/// <param name="ClosedBecause">Why nothing changes any more; null otherwise.</param>
/// <param name="RowVersion">Of the offering: every change of a teacher writes it (SR-12).</param>
public sealed record OfferingTeachersDto(
    int OfferingId, int TermId, int CalendarYear, int SemesterNo, string CourseCode, string Title, string ProgramCode, int AdmissionYear, string SectionName,
    IReadOnlyList<CurrentTeacherDto> Current, IReadOnlyList<PastTeacherDto> Past, IReadOnlyList<TeachingPartDto> Parts, bool IsDivisionOpen,
    bool CanChange, string? ClosedBecause, string RowVersion);

/// <param name="Status">Active, OnLeave or Left (FR-FAC-09).</param>
/// <param name="LacksRole">The account does not hold the role Teacher, so the person cannot open the offering.</param>
public sealed record CurrentTeacherDto(
    int AssignmentId, int FacultyId, string Name, string Designation, string DepartmentCode, string Status, DateTimeOffset AssignedAt, string? ApprovalReference,
    IReadOnlyList<string> Parts, bool LacksRole);

public sealed record PastTeacherDto(string Name, DateTimeOffset AssignedAt, DateTimeOffset EndedAt, string EndReason, string? ReplacedBy);

/// <param name="Key">For the form, for example "SemesterFinal-A".</param>
/// <param name="FacultyId">Who has it now; null when nobody.</param>
public sealed record TeachingPartDto(string Key, string Name, int? FacultyId);

/// <summary>A teacher who can be chosen: only what another department may see (FAC2).</summary>
public sealed record TeacherChoiceDto(int FacultyId, string Name, string Designation, string DepartmentCode);

/// <param name="Division">The teacher of each part by its key; needed once there are two teachers.</param>
/// <param name="ApprovalReference">The recommendation of the Academic Committee, where the department records it.</param>
public sealed record AssignTeacherRequest(
    int OfferingId, string RowVersion, int FacultyId, IReadOnlyDictionary<string, int> Division, string? ApprovalReference);

public sealed record ReplaceTeacherRequest(int AssignmentId, string RowVersion, int NewFacultyId, string Reason, string? ApprovalReference);

/// <param name="Division">The new division, when two or more teachers are left.</param>
public sealed record EndTeacherRequest(int AssignmentId, string RowVersion, string Reason, IReadOnlyDictionary<string, int> Division);

/// <summary>A section with its mentor (FR-FAC-10).</summary>
public sealed record SectionMentorDto(
    int SectionId, string ProgramCode, int AdmissionYear, string SectionName, string? MentorName, string? MentorStatus, DateTimeOffset? Since, bool CanChange,
    string RowVersion);

public sealed record MentorDto(SectionMentorDto Section, IReadOnlyList<TeacherChoiceDto> Choices, IReadOnlyList<PastTeacherDto> Past);

/// <param name="TermId">Null: the present semester, or else the newest.</param>
public sealed record TeachingLoadRequest(int? TermId, int? DepartmentId, string? Text, int PageNumber = 1);

/// <summary>FR-FAC-11: one teacher in one semester.</summary>
/// <param name="Credits">Shared offerings count equally for each teacher, and a course over two semesters half in each (FAC2, open point 2).</param>
/// <param name="Replaced">Offerings that somebody else took over, with the dates and without credits.</param>
public sealed record TeachingLoadDto(
    int FacultyId, string Name, string Designation, string DepartmentCode, decimal Credits, IReadOnlyList<LoadLineDto> Offerings, IReadOnlyList<string> Replaced,
    IReadOnlyList<string> ExaminationDuties);

public sealed record LoadLineDto(string CourseCode, string Batch, string SectionName, decimal CourseCredits, int Teachers, decimal Credits);

/// <param name="Term">Null when no semester is published yet.</param>
public sealed record TeachingLoadPageDto(IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, PagedResult<TeachingLoadDto> Teachers, bool CanExport);
