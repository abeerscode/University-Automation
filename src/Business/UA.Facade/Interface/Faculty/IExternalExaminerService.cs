using UA.Facade.DTO.Faculty;
using UA.Framework.Common;

namespace UA.Facade.Interface.Faculty;

/// <summary>
/// The examiners and committee members of other universities (FR-FAC-06), kept by the examination office. Their account has no role: it opens only the duties
/// and the committee that they are assigned to (FR-EXM-02, FR-EXM-03).
/// </summary>
public interface IExternalExaminerService
{
    Task<PagedResult<ExternalExaminerDto>> SearchAsync(string? text, int pageNumber, CancellationToken cancellationToken = default);

    Task<ExternalExaminerDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Active accounts without a profile and without a role, by a part of the name.</summary>
    Task<IReadOnlyList<AccountChoiceDto>> FindAccountsAsync(string? text, CancellationToken cancellationToken = default);

    Task<AccountChoiceDto> GetAccountAsync(int accountId, CancellationToken cancellationToken = default);

    /// <returns>The ID of the profile.</returns>
    Task<int> AddAsync(int accountId, SaveExternalExaminerRequest request, CancellationToken cancellationToken = default);

    Task SaveAsync(int id, string rowVersion, SaveExternalExaminerRequest request, CancellationToken cancellationToken = default);
}
