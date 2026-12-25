using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Facade.Interface.Academics;

/// <summary>
/// The offerings of each semester (FR-ACA-07, UR-19): generated from the curriculum of each batch, then adjusted by the
/// department. Every change goes to the audit log.
/// </summary>
/// <remarks>
/// Every method throws <see cref="Framework.Exceptions.AccessDeniedException"/> outside the user's departments, and those that
/// change something throw <see cref="Framework.Exceptions.BusinessRuleException"/> once the semester is over.
/// </remarks>
public interface IOfferingService
{
    /// <summary>The semesters whose calendar is published, the newest first. Only these can have offerings.</summary>
    Task<IReadOnlyList<OfferingTermDto>> GetTermsAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<OfferingListItemDto>> SearchAsync(OfferingSearchRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Framework.Exceptions.NotFoundException">There is no such offering.</exception>
    Task<OfferingDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>What <see cref="GenerateAsync"/> would add for each batch of the user's departments.</summary>
    Task<IReadOnlyList<OfferingPlanDto>> GetPlanAsync(int termId, CancellationToken cancellationToken = default);

    /// <summary>Adds every offering that is missing and returns their number. A second run leaves manual changes as they are.</summary>
    Task<int> GenerateAsync(int termId, CancellationToken cancellationToken = default);

    Task<OfferingOptionsDto> GetOptionsAsync(int termId, int? sectionId, CancellationToken cancellationToken = default);

    /// <summary>Offers another course of the batch's curriculum to one section. Returns the ID of the offering.</summary>
    Task<int> AddAsync(int termId, int sectionId, int curriculumCourseId, CancellationToken cancellationToken = default);

    Task CancelAsync(int id, string rowVersion, string reason, CancellationToken cancellationToken = default);

    /// <summary>Sets a cancelled offering active again.</summary>
    Task RestoreAsync(int id, string rowVersion, CancellationToken cancellationToken = default);
}
