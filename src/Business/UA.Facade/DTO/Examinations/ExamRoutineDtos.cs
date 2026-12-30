using UA.Facade.Rules.Examinations;

namespace UA.Facade.DTO.Examinations;

/// <summary>From when to when papers are sat.</summary>
public sealed record ExamTimeDto(TimeOnly Start, TimeOnly End);

/// <summary>A written paper of an examination and where it stands in the routine.</summary>
/// <param name="Batches">The batches that take the course now.</param>
/// <param name="Students">With the retake and improvement students who have submitted the form.</param>
/// <param name="Date">Null while the paper has no day.</param>
/// <param name="Clashes">Students who sit another paper at the same time (BR-34).</param>
/// <param name="Problem">Why the paper cannot stay where it is, for example a holiday declared later; or null.</param>
public sealed record RoutinePaperDto(
    int ExamCourseId, string Code, string Title, IReadOnlyList<string> Batches, int Students, DateOnly? Date, ExamTimeDto? Time, int Clashes, string? Problem, bool MayChange);

/// <param name="Days">The days of the examination period without holidays.</param>
/// <param name="Seats">Of all rooms with seat rows and columns.</param>
/// <param name="Times">The sittings that the routine uses now.</param>
/// <param name="IsHidden">A draft that only the examination office sees.</param>
/// <param name="CannotPrepare">Why nobody can change the routine now, or null.</param>
public sealed record ExamRoutineDto(
    int ExamEventId, string Name, string RowVersion, DateOnly? From, DateOnly? To, IReadOnlyList<DateOnly> Days, int Rooms, int Seats, DateTimeOffset? PublishedAt,
    IReadOnlyList<RoutinePaperDto> Papers, IReadOnlyList<ExamTimeDto> Times, bool IsHidden, bool MayPrepare, bool MayPublish, string? CannotPrepare);

/// <param name="KeepsPlaced">Only the papers without a day get one; otherwise the whole draft is made anew.</param>
public sealed record PlanRoutineRequest(int ExamEventId, string RowVersion, IReadOnlyList<ExamTimeDto> Times, bool KeepsPlaced)
{
    /// <summary>Of a day.</summary>
    public const int MaxSittings = ExamRoutineRule.MaxSittings;
}

/// <param name="Unplaced">The codes of the papers for which no day had room.</param>
public sealed record PlanResultDto(int Placed, IReadOnlyList<string> Unplaced);

public sealed record MovePaperRequest(int ExamEventId, int ExamCourseId, string RowVersion, DateOnly Date, ExamTimeDto Time);
