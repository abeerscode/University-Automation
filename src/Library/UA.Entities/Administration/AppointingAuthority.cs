using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>
/// One entry of the list: a body or office may order one kind of appointment for one role. (FR-SEC-04, FR-SEC-05, BR-41,
/// Q-12, Q-19, Q-23)
/// </summary>
public class AppointingAuthority : AuditableEntity
{
    public AppointmentKind AppointmentKind { get; set; }

    public int RoleId { get; set; }

    public Role Role { get; set; } = null!;

    public int ApprovingBodyId { get; set; }

    public ApprovingBody ApprovingBody { get; set; } = null!;

    public AppointingAuthorityStatus Status { get; set; }

    public DateTimeOffset? InForceFrom { get; set; }

    public DateTimeOffset? EndedAt { get; set; }

    public ICollection<AppointingAuthorityChange> Changes { get; } = [];
}
