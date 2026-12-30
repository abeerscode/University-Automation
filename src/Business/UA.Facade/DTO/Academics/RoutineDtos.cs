using UA.Facade.DTO.Common;
using UA.Framework.Common;

namespace UA.Facade.DTO.Academics;

/// <param name="State">None, Draft or Published.</param>
/// <param name="Slots">Weekly classes that hold now or later.</param>
/// <param name="WithoutClass">Theory and sessional courses that have none.</param>
public sealed record SectionRoutineDto(int SectionId, string ProgramCode, int AdmissionYear, string SectionName, string State, int Slots, int WithoutClass, DateTimeOffset? PublishedAt);

public sealed record RoutineListDto(IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, PagedResult<SectionRoutineDto> Sections);

/// <summary>One weekly class.</summary>
/// <param name="Class">The section, for example "BSC-CSE 2026 A".</param>
/// <param name="EndsOn">Null when it holds until the end of teaching.</param>
/// <param name="Type">Theory or Sessional.</param>
public sealed record RoutineSlotDto(
    int Id, DayOfWeek Day, TimeOnly Start, TimeOnly End, string CourseCode, string CourseTitle, string Type, string Class, string Teacher, string Room, DateOnly StartsOn, DateOnly? EndsOn);

/// <param name="Planned">Weekly classes that hold now or later.</param>
public sealed record RoutineCourseDto(int OfferingId, string Code, string Title, string Type, IReadOnlyList<string> Teachers, int Planned);

/// <summary>The routine of a section.</summary>
/// <param name="Slots">Without those that have ended.</param>
/// <param name="Clashes">In words, one line for each pair of classes.</param>
/// <param name="CannotChange">Why nobody can change it; null when the user may.</param>
public sealed record SectionRoutineDetailsDto(
    int TermId, int CalendarYear, int TermSemesterNo, int SectionId, string SectionName, int? YearNo, int? SemesterNo, DateOnly? TeachingFrom, DateOnly? TeachingTo,
    DateTimeOffset? PublishedAt, IReadOnlyList<RoutineSlotDto> Slots, IReadOnlyList<RoutineCourseDto> Courses, IReadOnlyList<string> Clashes, bool MayManage, string? CannotChange, string RowVersion);

/// <summary>What the form of a weekly class offers.</summary>
/// <param name="Periods">Of the type of the course.</param>
/// <param name="EarliestStart">The first day that a new or changed class can hold.</param>
/// <param name="IsPublished">Then a change needs the day from which it holds.</param>
public sealed record RoutineSlotFormDto(
    SectionRoutineDetailsDto Routine, RoutineCourseDto Course, IReadOnlyList<OptionDto> Teachers, IReadOnlyList<RoomChoiceDto> Rooms, IReadOnlyList<OptionDto> Periods, DateOnly EarliestStart,
    bool IsPublished, RoutineSlotValues? Present);

public sealed record RoomChoiceDto(int Id, string Name, string Type, int Capacity);

/// <param name="LastPeriodId">Null for a class of one period.</param>
/// <param name="From">The first day it holds; null for as early as possible.</param>
public sealed record RoutineSlotValues(int FacultyId, int RoomId, DayOfWeek Day, int FirstPeriodId, int? LastPeriodId, DateOnly? From);

/// <param name="SlotId">Null for a new class.</param>
/// <param name="RowVersion">Of the routine; empty while the section has none.</param>
/// <param name="AcceptedClashes">The clashes that the user saw and accepts, in the words of the last answer. A new one is shown first.</param>
public sealed record SaveRoutineSlotRequest(int TermId, int SectionId, int OfferingId, int? SlotId, string RowVersion, RoutineSlotValues Values, IReadOnlyCollection<string> AcceptedClashes);

/// <summary>Whose week is shown.</summary>
/// <param name="By">Section, Teacher or Room; null for the own week of a teacher, and otherwise a section.</param>
public sealed record WeekRequest(int? TermId, string? By, int? Id);

/// <param name="Choices">The sections, teachers or rooms that have classes in the semester and that the user may see.</param>
public sealed record WeekDto(IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, string By, IReadOnlyList<OptionDto> Choices, OptionDto? Chosen, IReadOnlyList<RoutineSlotDto> Slots, bool CanExport);

/// <summary>The own week of a student or a teacher.</summary>
/// <param name="Terms">The semesters in which there is a published routine.</param>
/// <param name="Changes">Cancelled and make-up classes from today on.</param>
public sealed record MyRoutineDto(IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, IReadOnlyList<RoutineSlotDto> Slots, IReadOnlyList<ClassChangeDto> Changes);

/// <summary>UI-27, UI-29: the own classes of today, and the first ones after it.</summary>
/// <param name="NextOn">Null when no class follows in the teaching period.</param>
public sealed record MyDayDto(IReadOnlyList<RoutineSlotDto> Today, DateOnly? NextOn, RoutineSlotDto? Next);

/// <param name="State">Replaced, Upcoming, In force or Past.</param>
/// <param name="Theory">The start times.</param>
public sealed record ClassPeriodVersionDto(
    int VersionNo, DateOnly EffectiveFrom, string State, IReadOnlyList<TimeOnly> Theory, IReadOnlyList<TimeOnly> Sessional, string By, DateTimeOffset At, string? Reason);

/// <param name="ChangesFrom">The first day of the next semester.</param>
public sealed record ClassPeriodsDto(int DepartmentId, string DepartmentName, DateOnly ChangesFrom, IReadOnlyList<ClassPeriodVersionDto> Versions);
