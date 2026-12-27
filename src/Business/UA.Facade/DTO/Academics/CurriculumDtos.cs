namespace UA.Facade.DTO.Academics;

/// <param name="Status">Draft, Approved or Withdrawn; null for all.</param>
public sealed record CurriculumSearchRequest(int? DepartmentId, string? Status, int PageNumber);

/// <param name="MayEdit">It is a draft, and the user writes the curricula of the department.</param>
public sealed record CurriculumListItemDto(
    int Id, string DepartmentCode, string ProgramCode, int VersionNo, short EffectiveFromYear, string Status, string? ReferenceNo,
    decimal TotalCredits, bool MayEdit);

/// <summary>One curriculum version with its courses by year and semester (FR-ACA-02).</summary>
/// <param name="CreditProblems">Why the credits do not meet BR-06 yet; an approval is refused while there are any.</param>
/// <param name="OtherProblems">Other reasons that stop the approval, such as a mark scheme that is switched off.</param>
/// <param name="RowVersion">Every change names it, so that an edit and an approval at the same time are detected.</param>
public sealed record CurriculumVersionDto(
    int Id, int ProgramId, string ProgramCode, string ProgramName, int DepartmentId, string DepartmentCode, int VersionNo,
    short EffectiveFromYear, string Status, int? ApprovalRecordId, string? ReferenceNo, DateOnly? DecisionDate,
    int? SupersedesVersionNo, string? WithdrawalReason, IReadOnlyList<CurriculumSemesterDto> Semesters, decimal TotalCredits,
    IReadOnlyList<string> CreditProblems, IReadOnlyList<string> OtherProblems, bool CanEdit, bool CanApprove, bool CanWithdraw,
    IReadOnlyList<int> BatchYears, string RowVersion);

/// <param name="Credits">The credits that count in this semester (BR-06): a two-semester course counts in its second one.</param>
public sealed record CurriculumSemesterDto(int YearNo, int SemesterNo, decimal Credits, IReadOnlyList<CurriculumCourseDto> Courses);

/// <param name="PossiblePrerequisiteIds">The lines finished before this course starts, which alone may be its prerequisites (BR-08).</param>
public sealed record CurriculumCourseDto(
    int Id, string CourseCode, string Title, decimal Credits, string CourseType, int DurationSemesters, int MarkSchemeId,
    string MarkSchemeName, int YearNo, int SemesterNo, IReadOnlyList<CurriculumPrerequisiteDto> Prerequisites,
    IReadOnlyList<int> PossiblePrerequisiteIds);

public sealed record CurriculumPrerequisiteDto(int LineId, string CourseCode);

/// <summary>What a new draft can be made for and from.</summary>
public sealed record CurriculumCreateOptionsDto(IReadOnlyList<OptionDto> Programs, IReadOnlyList<CopySourceDto> CopySources);

public sealed record OptionDto(int Id, string Name);

public sealed record CopySourceDto(int Id, int ProgramId, string Name);

public sealed record MarkSchemeOptionDto(int Id, string Name, string CourseType);

/// <param name="CopyFromVersionId">A version of the same program whose courses, prerequisites, objectives and outcomes the draft starts with.</param>
public sealed record CreateCurriculumRequest(int ProgramId, short EffectiveFromYear, int? CopyFromVersionId);

public sealed record ChangeCurriculumYearRequest(int VersionId, string RowVersion, short EffectiveFromYear);

/// <param name="LineId">Null to add a course.</param>
/// <param name="DurationSemesters">2 only for a project or thesis over two semesters.</param>
public sealed record SaveCurriculumCourseRequest(
    int VersionId, string RowVersion, int? LineId, string CourseCode, string Title, decimal Credits, int YearNo, int SemesterNo,
    int DurationSemesters, int MarkSchemeId);

public sealed record RemoveCurriculumCourseRequest(int VersionId, string RowVersion, int LineId);

public sealed record SetPrerequisitesRequest(int VersionId, string RowVersion, int LineId, IReadOnlyList<int> RequiredLineIds);

/// <param name="ReferenceNo">The Academic Council's decision, recorded as an approval record of the type CUR (BR-41).</param>
public sealed record ApproveCurriculumRequest(int VersionId, string RowVersion, string ReferenceNo);

public sealed record WithdrawCurriculumRequest(int VersionId, string RowVersion, string Reason);
