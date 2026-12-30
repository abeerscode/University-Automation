using UA.Facade.DTO.Finance;
using UA.Framework.Common;

namespace UA.Facade.DTO.Examinations;

/// <summary>A course on the form of a student.</summary>
/// <param name="EntryType">Regular, Retake, Improvement or Special.</param>
public sealed record EntryCourseDto(string Code, string Title, string CourseType, decimal Credits, string EntryType, DateOnly? ExamDate = null, ExamTimeDto? ExamTime = null);

/// <summary>An earlier course that the student may sit again in this examination (FR-EXM-19).</summary>
/// <param name="ExamCourseId">The course as it is examined now.</param>
/// <param name="EntryType">Retake, Improvement or Special.</param>
/// <param name="EarlierGrade">The grade to replace or improve.</param>
/// <param name="AttemptsLeft">For a retake: with this one.</param>
/// <param name="IsChosen">It is on the submitted form.</param>
public sealed record EntryOfferDto(int ExamCourseId, string Code, string Title, decimal Credits, string EntryType, string EarlierGrade, int? AttemptsLeft, decimal Fee, bool IsChosen);

/// <summary>The exam entry form of the signed-in student for one examination (FR-EXM-04, BR-33).</summary>
/// <param name="Phase">Ahead, Open, Late or Closed.</param>
/// <param name="SubmittedAt">Null while nothing is submitted.</param>
/// <param name="CancelledReason">Why the submitted form does not count any more.</param>
/// <param name="ExaminationFee">What the form costs without the courses to sit again; null once it is submitted.</param>
/// <param name="LateFine">The fine that submitting, or adding a course, costs now; null when it costs none.</param>
/// <param name="Problem">Why nothing can be submitted or changed now.</param>
public sealed record MyExamEntryDto(
    int ExamEventId, string Name, int CalendarYear, int SemesterNo, string Phase, DateOnly OpenFrom, DateOnly OpenTo, DateOnly? LateFrom, DateOnly? LateTo, DateOnly? FeeDue, DateOnly ExamFrom, DateOnly ExamTo,
    DateTimeOffset? SubmittedAt, bool IsLate, string? CancelledReason, IReadOnlyList<EntryCourseDto> Courses, IReadOnlyList<EntryOfferDto> Offers, IReadOnlyList<DueDto> Dues,
    decimal? ExaminationFee, decimal? LateFine, string? Problem)
{
    /// <summary>The routine is published.</summary>
    public bool HasDates => Courses.Any(c => c.ExamDate is not null);

    public bool IsSubmitted => SubmittedAt is not null && CancelledReason is null;

    /// <summary>The last day of the window that runs now.</summary>
    public DateOnly LastDay => Phase == "Late" && LateTo is { } late ? late : OpenTo;
}

/// <summary>One student on the list of the examination office.</summary>
/// <param name="State">Submitted, Late, Missing or Cancelled.</param>
public sealed record ExamEntryListItemDto(
    string StudentId, string Name, string ProgramCode, int AdmissionYear, string Section, string State, DateTimeOffset? SubmittedAt, int RegularCourses, int OtherCourses);

/// <param name="Exam">Null when there is no examination yet.</param>
/// <param name="Counts">How many students are in each state.</param>
public sealed record ExamEntryPageDto(IReadOnlyList<ExamChoiceDto> Exams, ExamChoiceDto? Exam, IReadOnlyDictionary<string, int> Counts, PagedResult<ExamEntryListItemDto> Items);

public sealed record ExamChoiceDto(int Id, string Name);

public sealed record ExamEntrySearchRequest(int? ExamEventId, int? DepartmentId, string? State, string? Text, int PageNumber);
