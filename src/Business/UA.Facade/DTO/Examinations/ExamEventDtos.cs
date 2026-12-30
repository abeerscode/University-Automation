namespace UA.Facade.DTO.Examinations;

/// <param name="State">Upcoming, In progress, Past or Cancelled.</param>
/// <param name="Batches">The batches that study in the semester.</param>
/// <param name="Committees">Those with a committee.</param>
public sealed record ExamEventListItemDto(
    int Id, string Name, string Type, string State, DateOnly? FormFrom, DateOnly? FormTo, DateOnly? From, DateOnly? To, int Batches, int Committees);

/// <param name="Type">A value of <c>CalendarEventType</c>.</param>
public sealed record ExamDateDto(string Type, DateOnly Start, DateOnly End);

/// <summary>A batch of the semester with its committee, where there is one.</summary>
/// <param name="Courses">The courses that the committee examines in this event.</param>
public sealed record ExamBatchDto(
    int BatchId, string DepartmentCode, string ProgramCode, int AdmissionYear, int YearNo, int SemesterNo, int? CommitteeId, bool IsComplete, int Courses);

public sealed record ExamEventDto(
    int Id, string RowVersion, int TermId, int CalendarYear, int SemesterNo, string Name, string Type, string State, IReadOnlyList<ExamDateDto> Dates, int Forms, bool CanCancel,
    DateTimeOffset? CancelledAt, string? CancellationReason, IReadOnlyList<ExamBatchDto> Batches);

/// <param name="Types">The kinds of examination that this semester does not have yet.</param>
public sealed record ExamTermChoiceDto(int TermId, int CalendarYear, int SemesterNo, IReadOnlyList<string> Types);
