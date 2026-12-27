using UA.Facade.DTO.Academics;

namespace UA.Facade.Interface.Academics;

/// <summary>
/// The program educational objectives, the program outcomes and the course outcomes of a curriculum version (FR-ACA-03).
/// Whoever writes the department's curricula writes them, in a draft and also after the approval. After it they are switched
/// off instead of removed, and every change is in the audit log (BR-42, FR-SEC-07).
/// </summary>
public interface IOutcomeService
{
    /// <summary>The objectives and program outcomes of a version, and how far each course is.</summary>
    Task<VersionOutcomesDto> GetAsync(int versionId, CancellationToken cancellationToken = default);

    /// <summary>The course outcomes of one course, with their strength for each program outcome.</summary>
    Task<CourseOutcomesDto> GetCourseAsync(int versionId, int lineId, CancellationToken cancellationToken = default);

    /// <summary>Adds or changes a program educational objective.</summary>
    Task SaveObjectiveAsync(SaveObjectiveRequest request, CancellationToken cancellationToken = default);

    /// <summary>Adds or changes a program outcome.</summary>
    Task SaveProgramOutcomeAsync(SaveProgramOutcomeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Adds or changes a course outcome together with its mapping to the program outcomes.</summary>
    Task SaveCourseOutcomeAsync(SaveCourseOutcomeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Removes a line from a draft, with its mappings; switches it off, with a reason, once the version is approved.</summary>
    Task RemoveAsync(OutcomeLineRequest request, CancellationToken cancellationToken = default);

    /// <summary>Switches a line on again, with the mappings it had.</summary>
    Task RestoreAsync(OutcomeLineRequest request, CancellationToken cancellationToken = default);
}
