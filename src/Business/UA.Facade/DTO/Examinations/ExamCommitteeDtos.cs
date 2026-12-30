using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Facade.DTO.Examinations;

/// <summary>A person who can sit in a committee or get a duty.</summary>
/// <param name="Key">F and the ID of a teacher, or E and the ID of an external examiner.</param>
/// <param name="Affiliation">The code of the department, or the university of an external examiner.</param>
public sealed record ExamPersonDto(string Key, string Name, string Designation, string Affiliation, bool IsExternal);

/// <param name="CommitteeId">Null: not formed yet.</param>
/// <param name="CanForm">The user may record the committee.</param>
public sealed record CommitteeListItemDto(
    int BatchId, string DepartmentCode, string ProgramCode, int AdmissionYear, int YearNo, int SemesterNo, int? CommitteeId, string? Chairman, int Members, bool IsComplete, bool CanForm);

/// <param name="Term">Null when no semester is published yet.</param>
public sealed record CommitteeListDto(IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, PagedResult<CommitteeListItemDto> Items);

/// <param name="Role">Chairman, Internal or External.</param>
/// <param name="ReferenceNo">The own approval of a member who took over a seat.</param>
public sealed record CommitteeMemberDto(int Id, string Role, string Name, string Designation, string Affiliation, DateTimeOffset AppointedAt, string? ReferenceNo);

/// <param name="Cause">ConflictOfInterest, Unavailable or EnteredByMistake.</param>
public sealed record PastCommitteeMemberDto(string Role, string Name, string Affiliation, DateTimeOffset AppointedAt, DateTimeOffset EndedAt, string Cause, string Reason, string? Successor);

/// <param name="Part">A or B, for a paper with two parts.</param>
/// <param name="Section">Null: the scripts of all sections.</param>
public sealed record ExamDutyDto(int Id, string Type, string? Part, string? Section, string Name, string Affiliation, DateTimeOffset AssignedAt);

/// <param name="Open">What still has to be assigned, in words.</param>
/// <param name="DutyTypes">The duties that this kind of course has.</param>
public sealed record ExamCourseDutiesDto(
    int ExamCourseId, string CourseCode, string Title, string CourseType, bool HasTwoParts, IReadOnlyList<string> DutyTypes, IReadOnlyList<ExamDutyDto> Duties, IReadOnlyList<string> Open);

/// <param name="CanReplace">The user may replace a member.</param>
/// <param name="CanAssign">The user chairs the committee and may assign duties.</param>
/// <param name="EventName">The semester-final examination; null when the Controller has not created it yet.</param>
/// <param name="CoursesChanged">The offerings changed since the courses were taken over.</param>
public sealed record CommitteeDto(
    int Id, string RowVersion, int TermId, int CalendarYear, int TermSemesterNo, string DepartmentCode, string ProgramCode, int AdmissionYear, int YearNo, int SemesterNo, string ReferenceNo,
    IReadOnlyList<CommitteeMemberDto> Members, IReadOnlyList<PastCommitteeMemberDto> PastMembers, bool IsComplete, bool CanReplace, bool CanAssign, string? EventName, bool CoursesChanged,
    IReadOnlyList<ExamCourseDutiesDto> Courses, IReadOnlyList<ExamDutyDto> Tabulators, int TabulatorsNeeded);

/// <summary>What the form for a new committee offers.</summary>
public sealed record CommitteeFormDto(
    int BatchId, int TermId, int CalendarYear, int TermSemesterNo, string DepartmentCode, string ProgramCode, int AdmissionYear, int YearNo, int SemesterNo, IReadOnlyList<ExamPersonDto> People);

/// <param name="Internal">The keys of the three internal members.</param>
public sealed record FormCommitteeRequest(int BatchId, int TermId, string ReferenceNo, string Chairman, IReadOnlyList<string> Internal, string External);

/// <param name="Cause">A value of <c>CommitteeEndCause</c>.</param>
public sealed record ReplaceMemberRequest(int CommitteeId, string RowVersion, int MemberId, string Person, string Cause, string Reason, string ReferenceNo);

/// <param name="ExamCourseId">Null for a tabulator.</param>
public sealed record AssignDutyRequest(int CommitteeId, string RowVersion, int? ExamCourseId, string Type, string? Part, int? SectionId, string Person);

/// <summary>What the form for a duty offers.</summary>
/// <param name="Course">Null for a tabulator.</param>
/// <param name="Sections">The sections whose scripts can be given apart; empty when the duty is not per section.</param>
public sealed record DutyFormDto(CommitteeDto Committee, ExamCourseDutiesDto? Course, string Type, IReadOnlyList<ExamSectionDto> Sections, IReadOnlyList<ExamPersonDto> People);

public sealed record ExamSectionDto(int Id, string Name);

/// <summary>A duty or a seat of the user, for "My examination duties".</summary>
/// <param name="Type">A value of <c>ExamDutyType</c>, or CommitteeChairman or CommitteeMember.</param>
/// <param name="CommitteeId">Set for a seat in a committee, which its members may open.</param>
/// <param name="PaperDate">When the paper is sat, once the routine is published (FR-EXM-06).</param>
public sealed record MyExamDutyDto(
    string Type, int? CommitteeId, string ProgramCode, int AdmissionYear, int CalendarYear, int TermSemesterNo, string? CourseCode, string? CourseTitle, string? Part, string? Section,
    DateOnly? ExaminationsFrom, DateOnly? ExaminationsTo, DateTimeOffset AssignedAt, DateOnly? PaperDate = null, ExamTimeDto? PaperTime = null);
