using UA.Facade.DTO.Examinations;
using UA.Framework.Common;

namespace UA.Facade.Interface.Examinations;

/// <summary>The semester-final and special examinations (FR-EXM-01). Only the Controller creates them; their dates are in the academic calendar.</summary>
public interface IExamEventService
{
    Task<PagedResult<ExamEventListItemDto>> ListAsync(int pageNumber, CancellationToken cancellationToken = default);

    /// <summary>UI-32: the examinations that are not over, the next one first. Null for everybody but the Controller and the examination office.</summary>
    Task<IReadOnlyList<ExamEventListItemDto>?> FindCurrentAsync(CancellationToken cancellationToken = default);

    Task<ExamEventDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The published semesters that still lack an examination.</summary>
    Task<IReadOnlyList<ExamTermChoiceDto>> GetChoicesAsync(CancellationToken cancellationToken = default);

    /// <returns>The ID of the examination.</returns>
    Task<int> CreateAsync(int termId, string type, CancellationToken cancellationToken = default);

    /// <summary>Only for an examination created by mistake, while no student has submitted a form.</summary>
    Task CancelAsync(int id, string rowVersion, string reason, CancellationToken cancellationToken = default);
}
