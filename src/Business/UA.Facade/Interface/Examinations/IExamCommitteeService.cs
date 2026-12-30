using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;

namespace UA.Facade.Interface.Examinations;

/// <summary>
/// The examination committee of each batch and semester (FR-EXM-02, BR-30). The Department Chairman records it with the approval of the
/// Academic Committee; the readers of the department and its own members see it.
/// </summary>
public interface IExamCommitteeService
{
    Task<CommitteeListDto> SearchAsync(int? termId, int? departmentId, int pageNumber, CancellationToken cancellationToken = default);

    /// <summary>UI-30: the batches without a committee, per semester that is not over. Null for a user who records none.</summary>
    Task<IReadOnlyList<OpenOfferingsDto>?> FindMissingAsync(CancellationToken cancellationToken = default);

    Task<CommitteeDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The batch and the people for a new committee.</summary>
    Task<CommitteeFormDto> GetFormAsync(int batchId, int termId, CancellationToken cancellationToken = default);

    /// <returns>The ID of the committee.</returns>
    Task<int> FormAsync(FormCommitteeRequest request, CancellationToken cancellationToken = default);

    /// <summary>The people who can take the seat of a member.</summary>
    Task<IReadOnlyList<ExamPersonDto>> GetSuccessorsAsync(int committeeId, int memberId, CancellationToken cancellationToken = default);

    Task ReplaceAsync(ReplaceMemberRequest request, CancellationToken cancellationToken = default);
}
