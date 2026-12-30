using UA.Facade.DTO.Examinations;

namespace UA.Facade.Interface.Examinations;

/// <summary>FR-EXM-07, BR-34: students who would sit two papers at the same time, and the make-up days for the second paper.</summary>
public interface IExamClashService
{
    Task<ExamClashesDto> GetAsync(int examEventId, CancellationToken cancellationToken = default);

    /// <summary>Puts the second paper of the clashing students on a make-up day, or moves a make-up paper.</summary>
    Task PlaceAsync(MakeUpPaperRequest request, CancellationToken cancellationToken = default);

    /// <summary>The students of a make-up paper sit it at the ordinary time again. Only while nobody has a clash there.</summary>
    Task ReturnAsync(int examEventId, int sittingId, string rowVersion, CancellationToken cancellationToken = default);
}
