using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The definition of each single-value parameter of Section 13. (FR-SEC-08, SR-03, BR-01, NFR-MNT-01)</summary>
public class ConfigurationParameter : AuditableEntity
{
    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public ParameterDataType DataType { get; set; }

    public string? Unit { get; set; }

    public decimal? MinValue { get; set; }

    public decimal? MaxValue { get; set; }

    public int OwnerRoleId { get; set; }

    public Role OwnerRole { get; set; } = null!;

    public int? AuthorityBodyId { get; set; }

    public ApprovingBody? AuthorityBody { get; set; }

    public ParameterAppliesFrom AppliesFrom { get; set; }

    public bool IsPerDepartment { get; set; }

    public string RequirementId { get; set; } = "";

    public ICollection<ConfigurationParameterValue> Values { get; } = [];
}
