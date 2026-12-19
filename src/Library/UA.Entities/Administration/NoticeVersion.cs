using UA.Entities.Academics;
using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>Every version of a notice and its approval. (FR-SEC-06, FR-SEC-10, FR-WEB-03, FR-WEB-07, BR-43)</summary>
public class NoticeVersion : AuditableEntity
{
    public int NoticeId { get; set; }

    public Notice Notice { get; set; } = null!;

    public int VersionNo { get; set; }

    public string Title { get; set; } = "";

    public string Body { get; set; } = "";

    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public bool IsPublic { get; set; }

    public DateOnly? ExpiresOn { get; set; }

    public NoticeStatus Status { get; set; }

    public int? DecidedBy { get; set; }

    public UserAccount? DecidedByUser { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }

    public string? DecisionNote { get; set; }

    public DateTimeOffset? PublishedAt { get; set; }
}
