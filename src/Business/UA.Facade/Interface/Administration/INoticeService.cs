using UA.Facade.DTO.Administration;
using UA.Framework.Common;

namespace UA.Facade.Interface.Administration;

/// <summary>
/// Writing, approving and withdrawing notices (FR-SEC-10). Every change is a new version. A public notice waits until a
/// person other than its author approves it (BR-43, FR-WEB-07); any other is published at once.
/// </summary>
public interface INoticeService
{
    /// <summary>The notices of the departments this user writes for, the newest first.</summary>
    /// <param name="status">The status of the newest version; null for all.</param>
    Task<PagedResult<NoticeListItemDto>> ListAsync(string? status, int pageNumber, CancellationToken cancellationToken = default);

    /// <summary>For the dashboard: what this user can decide now, the oldest first; null for a user who approves no notices.</summary>
    Task<IReadOnlyList<NoticeListItemDto>?> ListWaitingAsync(CancellationToken cancellationToken = default);

    Task<NoticeDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default);

    Task<NoticeAudienceDto> GetAudienceAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves a draft, or submits it. Returns the ID of the notice.</summary>
    Task<int> SaveAsync(SaveNoticeRequest request, CancellationToken cancellationToken = default);

    Task DecideAsync(NoticeDecision decision, CancellationToken cancellationToken = default);

    /// <summary>Takes the notice down. It stays in the list.</summary>
    Task WithdrawAsync(int id, string reason, CancellationToken cancellationToken = default);
}

/// <summary>The published notices for their readers (FR-SEC-10, FR-WEB-03).</summary>
public interface INoticeBoardService
{
    /// <summary>
    /// A signed-in user sees the notices of the university, of their departments and the public ones; a visitor only the
    /// public ones.
    /// </summary>
    Task<PagedResult<PublishedNoticeDto>> ListAsync(int pageNumber, CancellationToken cancellationToken = default);

    Task<PublishedNoticeDto> GetAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>Sends published notices to the people they are for. Called by a background job (SR-15).</summary>
public interface INoticeDeliveryService
{
    /// <summary>Queues the next messages and returns how many. It goes on where it stopped, also after a restart.</summary>
    Task<int> DeliverAsync(CancellationToken cancellationToken = default);

    /// <summary>How many of its readers the published version has reached.</summary>
    Task<NoticeDeliveryDto> GetProgressAsync(int versionId, CancellationToken cancellationToken = default);
}
