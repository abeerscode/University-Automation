using UA.Facade.DTO.Common;
using UA.Framework.Common;

namespace UA.Facade.DTO.Administration;

/// <param name="Kind">Acting or Permanent.</param>
/// <param name="State">Proposed, In force, Not adopted or Ended.</param>
/// <param name="Waiting">Add or End when a change waits for the second person, otherwise null.</param>
/// <param name="MayEnd">The user may propose to end the entry.</param>
public sealed record AppointingAuthorityDto(
    int Id, string Kind, string RoleName, string BodyName, string State, DateTimeOffset? InForceFrom, DateTimeOffset? EndedAt,
    string? Waiting, bool MayEnd);

/// <param name="MayPropose">The user may propose changes to the list.</param>
public sealed record AppointingAuthorityListDto(PagedResult<AppointingAuthorityDto> Page, bool MayPropose);

/// <param name="Changes">The newest first.</param>
/// <param name="MayDecide">The user may confirm or reject the change that waits.</param>
/// <param name="MayWithdraw">The user entered the change that waits.</param>
/// <param name="WhyNot">Why a user who keeps the list can neither end the entry nor decide on its change now; otherwise null.</param>
public sealed record AppointingAuthorityDetailsDto(
    AppointingAuthorityDto Entry, IReadOnlyList<AuthorityChangeDto> Changes, bool MayDecide, bool MayWithdraw, string? WhyNot);

/// <param name="ChangeType">Add or End.</param>
/// <param name="Status">Pending, Confirmed, Rejected or Withdrawn.</param>
/// <param name="ReferenceNo">The Syndicate's decision.</param>
/// <param name="IsDecisionCurrent">False when the record of the decision was corrected since.</param>
public sealed record AuthorityChangeDto(
    int Id, string ChangeType, string Status, string Reason, int ApprovalRecordId, string ReferenceNo, string DecisionSubject,
    DateOnly DecisionDate, bool IsDecisionCurrent, string RequestedBy, DateTimeOffset RequestedAt, string? DecidedBy,
    DateTimeOffset? DecidedAt, string? DecisionNote);

/// <param name="Kind">Acting or Permanent.</param>
/// <param name="ReferenceNo">The approval record of the Syndicate's decision, of the type AUTH.</param>
public sealed record NewAppointingAuthority(string Kind, string RoleCode, string BodyCode, string ReferenceNo, string Reason);

public sealed record AuthorityChoicesDto(IReadOnlyList<RoleDto> Roles, IReadOnlyList<ApprovingBodyDto> Bodies);
