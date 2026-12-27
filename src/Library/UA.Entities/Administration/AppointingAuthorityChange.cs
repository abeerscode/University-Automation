using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>
/// A proposed change to the list of appointing authorities, with the Syndicate's decision and the confirmation of a second
/// person. (FR-SEC-05, FR-SEC-07, BR-41, BR-43, Q-20, Q-21, Q-22)
/// </summary>
public class AppointingAuthorityChange : AuditableEntity
{
    public int AppointingAuthorityId { get; set; }

    public AppointingAuthority AppointingAuthority { get; set; } = null!;

    public AuthorityChangeType ChangeType { get; set; }

    public int ApprovalRecordId { get; set; }

    public ApprovalRecord ApprovalRecord { get; set; } = null!;

    public string Reason { get; set; } = "";

    public int RequestedById { get; set; }

    public UserAccount RequestedBy { get; set; } = null!;

    public DateTimeOffset RequestedAt { get; set; }

    public AuthorityChangeStatus Status { get; set; }

    public int? DecidedById { get; set; }

    public UserAccount? DecidedBy { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }

    public string? DecisionNote { get; set; }
}
