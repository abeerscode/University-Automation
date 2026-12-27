namespace UA.Facade.DTO.Administration;

/// <param name="Status">The status of the newest version, or Withdrawn.</param>
/// <param name="MayEdit">The user can write a new version or go on with the draft.</param>
public sealed record NoticeListItemDto(
    int Id, string Title, string? DepartmentName, bool IsPublic, string Status, string Author, DateTimeOffset CreatedAt, DateOnly? ExpiresOn,
    bool MayEdit);

/// <param name="Delivery">How far the messages of the published version are; null when none is published.</param>
/// <param name="Versions">The newest first, without those for departments this user does not write for.</param>
/// <param name="MayChange">Whether this user can write a new version or go on with the draft.</param>
/// <param name="MayDecide">Whether this user can approve or reject the newest version.</param>
public sealed record NoticeDetailsDto(
    int Id, DateTimeOffset? WithdrawnAt, NoticeDeliveryDto? Delivery, bool MayChange, bool MayDecide, IReadOnlyList<NoticeVersionDto> Versions);

/// <summary>The state of the job that makes the messages (SR-15). The emails then go through the queue.</summary>
/// <param name="Reached">The readers who have their message.</param>
/// <param name="Total">All readers it is for.</param>
/// <param name="IsRunning">False when it is finished, or when the notice is too old or no longer shown.</param>
public sealed record NoticeDeliveryDto(int Reached, int Total, bool IsRunning)
{
    public int Percentage => Total == 0 ? 100 : 100 * Reached / Total;
}

/// <param name="RowVersion">A change of a draft names it, so that two windows do not overwrite each other.</param>
public sealed record NoticeVersionDto(
    int Id, int VersionNo, string Title, string Body, int? DepartmentId, string? DepartmentName, bool IsPublic, DateOnly? ExpiresOn,
    string Status, string Author, DateTimeOffset CreatedAt, string? DecidedBy, DateTimeOffset? DecidedAt, string? DecisionNote,
    DateTimeOffset? PublishedAt, string RowVersion);

/// <param name="ForUniversity">Whether this user may address the whole university.</param>
/// <param name="Departments">The departments this user may address.</param>
public sealed record NoticeAudienceDto(bool ForUniversity, IReadOnlyList<Common.DepartmentDto> Departments);

/// <param name="NoticeId">Null for a new notice.</param>
/// <param name="LatestVersionId">The newest version as the user saw it; null for a new notice.</param>
/// <param name="RowVersion">Of that version.</param>
/// <param name="DepartmentId">Null for the whole university.</param>
/// <param name="Submit">False keeps it as a draft.</param>
public sealed record SaveNoticeRequest(
    int? NoticeId, int? LatestVersionId, string? RowVersion, string Title, string Body, int? DepartmentId, bool IsPublic,
    DateOnly? ExpiresOn, bool Submit);

/// <param name="VersionId">The version the approver read.</param>
/// <param name="Note">Required for a rejection.</param>
public sealed record NoticeDecision(int NoticeId, int VersionId, bool Approve, string? Note);

/// <summary>A notice as its readers see it.</summary>
public sealed record PublishedNoticeDto(int Id, string Title, string Body, string? DepartmentName, DateTimeOffset PublishedAt);
