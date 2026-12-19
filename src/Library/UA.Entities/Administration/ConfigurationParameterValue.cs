using UA.Entities.Academics;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The versions of each value. (FR-SEC-08, SR-03, BR-42, NFR-DAT-02)</summary>
public class ConfigurationParameterValue : AuditableEntity
{
    public int ConfigurationParameterId { get; set; }

    public ConfigurationParameter ConfigurationParameter { get; set; } = null!;

    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public int VersionNo { get; set; }

    public string Value { get; set; } = "";

    public DateOnly EffectiveFrom { get; set; }

    public int? SupersedesId { get; set; }

    public ConfigurationParameterValue? Supersedes { get; set; }

    public bool IsCurrent { get; set; } = true;

    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    public string? Reason { get; set; }
}
