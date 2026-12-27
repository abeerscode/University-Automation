using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Facade.Interface.Academics;

/// <summary>
/// The curriculum versions of the programs (FR-ACA-02, BR-05 to BR-08). A department writes a Draft; the Registrar records
/// the Academic Council's approval (BR-41), after which the version never changes. Batches are linked to it by FR-ACA-06.
/// </summary>
public interface ICurriculumService
{
    /// <summary>The versions of the departments the user may see, newest first, 20 per page.</summary>
    Task<PagedResult<CurriculumListItemDto>> SearchAsync(CurriculumSearchRequest request, CancellationToken cancellationToken = default);

    /// <summary>One version with its courses, its credits and what the user may do with it.</summary>
    Task<CurriculumVersionDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The programs the user may write a curriculum for, and the versions a draft may start from.</summary>
    Task<CurriculumCreateOptionsDto> GetCreateOptionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Starts a Draft, empty or as a copy of another version of the program.</summary>
    /// <returns>The ID of the new version.</returns>
    Task<int> CreateAsync(CreateCurriculumRequest request, CancellationToken cancellationToken = default);

    /// <summary>Changes the first admission year of a Draft.</summary>
    Task ChangeYearAsync(ChangeCurriculumYearRequest request, CancellationToken cancellationToken = default);

    /// <summary>The mark schemes of the version's department that new courses may use (BR-07, BR-13 to BR-15).</summary>
    Task<IReadOnlyList<MarkSchemeOptionDto>> GetMarkSchemesAsync(int versionId, CancellationToken cancellationToken = default);

    /// <summary>Adds a course to a Draft, or changes one.</summary>
    Task SaveCourseAsync(SaveCurriculumCourseRequest request, CancellationToken cancellationToken = default);

    /// <summary>Removes a course from a Draft, with its course outcomes and the prerequisites that name it.</summary>
    Task RemoveCourseAsync(RemoveCurriculumCourseRequest request, CancellationToken cancellationToken = default);

    /// <summary>Replaces the prerequisites of a course of a Draft (BR-08).</summary>
    Task SetPrerequisitesAsync(SetPrerequisitesRequest request, CancellationToken cancellationToken = default);

    /// <summary>Records the Academic Council's approval. The credits must meet BR-06; the approver did not write the draft (BR-43).</summary>
    Task ApproveAsync(ApproveCurriculumRequest request, CancellationToken cancellationToken = default);

    /// <summary>Withdraws a Draft, or an Approved version that no batch follows. It stays readable.</summary>
    Task WithdrawAsync(WithdrawCurriculumRequest request, CancellationToken cancellationToken = default);
}
