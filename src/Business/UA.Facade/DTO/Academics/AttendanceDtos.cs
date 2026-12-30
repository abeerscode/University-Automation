using UA.Facade.DTO.Common;
using UA.Framework.Common;

namespace UA.Facade.DTO.Academics;

/// <summary>An offering of the signed-in teacher, with the state of its classes.</summary>
/// <param name="ToRecord">Classes whose time has come and that nobody has recorded.</param>
public sealed record MyClassOfferingDto(int OfferingId, string Code, string Title, string Type, string Class, int Students, int Held, int ToRecord);

/// <param name="LockOn">The last day for entries; null while the calendar has none.</param>
public sealed record MyClassesDto(IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, DateOnly? LockOn, bool IsLocked, IReadOnlyList<MyClassOfferingDto> Offerings);

/// <summary>Which class: a saved one, or one that is due by the routine.</summary>
public sealed record ClassKey(int OfferingId, int? SessionId, int? SlotId, DateOnly? Date);

/// <param name="State">ToRecord, Upcoming, Planned (a make-up class), Held or Cancelled.</param>
public sealed record ClassDto(
    ClassKey Key, DateOnly Date, TimeOnly Start, TimeOnly End, string Room, string Teacher, string State, bool IsMakeUp, int Present, int Late, int Absent, string? Reason);

/// <summary>An offering on the pages of its classes.</summary>
public sealed record ClassOfferingDto(int OfferingId, int TermId, int CalendarYear, int SemesterNo, string Code, string Title, string Type, string Class, DateOnly? LockOn, bool IsLocked);

/// <param name="MayPlan">The user may add a make-up class.</param>
public sealed record OfferingClassesDto(ClassOfferingDto Offering, PagedResult<ClassDto> Classes, bool MayPlan);

/// <param name="Status">Present, Absent or Late; null before the first save.</param>
/// <param name="IsExcused">The day is excused, so an absence is left out.</param>
public sealed record ClassStudentDto(int LineId, string StudentId, string Name, string? Status, bool IsExcused);

/// <summary>One class with its attendance.</summary>
/// <param name="CannotChange">Why the user can only read; null when the class can be changed.</param>
/// <param name="NeedsReason">The 3 days are over: the Chairman says why.</param>
/// <param name="CannotRecord">Why the attendance cannot be entered yet, while the class can still be cancelled.</param>
public sealed record ClassSheetDto(
    ClassOfferingDto Offering, ClassDto Class, IReadOnlyList<ClassStudentDto> Students, DateOnly? ChangeableUntil, string? CannotChange, bool NeedsReason, string? CannotRecord,
    IReadOnlyList<ClassCorrectionDto> Corrections, string RowVersion);

public sealed record ClassCorrectionDto(DateTimeOffset At, string By, string Reason);

/// <param name="Statuses">For each line of the class list: Present, Absent or Late.</param>
/// <param name="Reason">Only for a change after the 3 days.</param>
public sealed record SaveAttendanceRequest(ClassKey Key, string RowVersion, IReadOnlyDictionary<int, string> Statuses, string? Reason);

/// <summary>What the form of a make-up class offers.</summary>
/// <param name="Cancelled">Cancelled classes without a make-up class.</param>
public sealed record MakeUpFormDto(ClassOfferingDto Offering, IReadOnlyList<RoomChoiceDto> Rooms, IReadOnlyList<OptionDto> Cancelled, DateOnly From, DateOnly To, int Minutes);

public sealed record MakeUpRequest(int OfferingId, DateOnly Date, TimeOnly Start, TimeOnly End, int RoomId, int? MakesUpForId, IReadOnlyCollection<string> AcceptedClashes);

/// <summary>A class that nobody has recorded yet (UI-29).</summary>
public sealed record ClassToRecordDto(ClassKey Key, DateOnly Date, TimeOnly Start, string CourseCode, string Class);

/// <param name="Marks">By the scale of the department (BR-12), out of its maximum.</param>
public sealed record CourseAttendanceDto(int OfferingId, string Code, string Title, string Type, int Counted, int Attended, int Excused, decimal? Percent, decimal? Marks);

/// <param name="Standing">Collegiate, NonCollegiate, DisCollegiate or NotApplicable.</param>
public sealed record StudentAttendanceDto(int RegistrationId, string StudentId, string Name, string Section, IReadOnlyList<CourseAttendanceDto> Courses, decimal? Average, string Standing);

/// <param name="Collegiate">The percentages of the standing.</param>
/// <param name="IsFixed">The attendance is locked and the standing is stored.</param>
public sealed record MyAttendanceDto(
    IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, StudentAttendanceDto? Attendance, decimal Collegiate, decimal DisCollegiate, bool IsFixed, DateOnly? LockOn,
    IReadOnlyList<ExcusedDaysDto> Excused);

/// <summary>How many students of a department are below the collegiate percentage now (UI-30).</summary>
public sealed record StandingCountsDto(int TermId, int NonCollegiate, int DisCollegiate);

public sealed record ExcusedDaysDto(DateOnly From, DateOnly To, string State);

/// <param name="SectionId">Null for all sections, without the courses.</param>
/// <param name="Standing">Null for all.</param>
public sealed record AttendanceRequest(int? TermId, int? SectionId, string? Standing, int PageNumber);

/// <param name="WithoutClass">Courses in which no class was held yet: their attendance marks stay empty at the lock.</param>
public sealed record AttendancePageDto(
    IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, IReadOnlyList<OptionDto> Sections, OptionDto? Section, PagedResult<StudentAttendanceDto> Students, DateOnly? LockOn, bool IsLocked,
    IReadOnlyList<string> WithoutClass, bool CanExport);

/// <summary>The section that the signed-in person mentors (FR-FAC-10).</summary>
public sealed record MentoredSectionDto(int SectionId, string Name);

public sealed record MyMentoredAttendanceDto(IReadOnlyList<MentoredSectionDto> Sections, AttendancePageDto? Attendance);

/// <param name="State">Requested, Approved, Refused, Withdrawn or Revoked.</param>
public sealed record ExcusedAbsenceDto(
    int Id, string StudentId, string StudentName, string Section, int CalendarYear, int SemesterNo, DateOnly From, DateOnly To, int Days, string EndorsedBy, DateOnly EndorsedOn, string State,
    string RequestedBy, DateTimeOffset RequestedAt, string? DecidedBy, DateTimeOffset? DecidedAt, string? DecisionReason, string? ApprovalNo, string? RevocationReason, DateOnly? LockOn,
    bool MayWithdraw, bool MayDecide, bool MayRevoke, bool MayReplace, string RowVersion);

/// <param name="CorrectsId">The revoked approval that this one replaces.</param>
public sealed record ExcuseRequest(string StudentId, DateOnly From, DateOnly To, string EndorsedBy, DateOnly EndorsedOn, int? CorrectsId);

/// <param name="State">Replaced, Upcoming, In force or Past.</param>
public sealed record AttendanceScaleVersionDto(
    int VersionNo, DateOnly EffectiveFrom, string State, decimal MaximumMarks, IReadOnlyList<ScaleBandDto> Bands, string By, DateTimeOffset At, string? Reason);

public sealed record ScaleBandDto(decimal LowerBound, decimal Marks);

/// <param name="ChangesFrom">The first day of the next semester.</param>
public sealed record AttendanceScaleDto(int DepartmentId, string DepartmentName, DateOnly ChangesFrom, IReadOnlyList<AttendanceScaleVersionDto> Versions);

/// <summary>A make-up or cancelled class of the coming days, for the page of the routine.</summary>
public sealed record ClassChangeDto(DateOnly Date, TimeOnly Start, TimeOnly End, string CourseCode, string CourseTitle, string Class, string Teacher, string Room, bool IsCancelled, string? Reason);
