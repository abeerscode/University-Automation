namespace UA.Facade.DTO.Examinations;

/// <param name="Other">The paper that stays, where there is a clash.</param>
public sealed record ClashStudentDto(string StudentId, string Name, string? Other);

/// <summary>A paper that some students cannot sit at its time (BR-34).</summary>
public sealed record PaperClashDto(int ExamCourseId, string Code, string Title, DateOnly Date, ExamTimeDto Time, IReadOnlyList<ClashStudentDto> Students);

/// <summary>A paper on a make-up day.</summary>
/// <param name="IsNeeded">False when no student has a clash at the ordinary time any more.</param>
/// <param name="Problem">Why it cannot stay there, or null.</param>
public sealed record MakeUpPaperDto(
    int SittingId, int ExamCourseId, string Code, string Title, DateOnly Date, ExamTimeDto Time, IReadOnlyList<ClashStudentDto> Students, bool IsNeeded, string? Problem, bool MayChange);

/// <param name="MakeUpDays">The make-up days of the calendar without holidays.</param>
/// <param name="CannotChange">Why no paper can move to a make-up day now, or null.</param>
public sealed record ExamClashesDto(
    int ExamEventId, string Name, string RowVersion, bool IsPublished, IReadOnlyList<DateOnly> MakeUpDays, IReadOnlyList<PaperClashDto> Clashes, IReadOnlyList<MakeUpPaperDto> MakeUps, bool MayChange,
    string? CannotChange);

/// <param name="SittingId">The make-up sitting that moves; null: the clashing students of the paper get their first one.</param>
public sealed record MakeUpPaperRequest(int ExamEventId, string RowVersion, int ExamCourseId, int? SittingId, DateOnly Date, ExamTimeDto Time);
