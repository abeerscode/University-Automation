using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The notice itself; everything that can be edited is in its versions. (FR-SEC-10, FR-WEB-03, FR-WEB-07)</summary>
public class Notice : AuditableEntity
{
    public DateTimeOffset? WithdrawnAt { get; set; }

    public ICollection<NoticeVersion> Versions { get; } = [];
}
