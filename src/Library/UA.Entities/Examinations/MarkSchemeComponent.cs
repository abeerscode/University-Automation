using UA.Entities.Common;
using UA.Entities.Examinations.Enums;

namespace UA.Entities.Examinations;

/// <summary>A part of a mark scheme version; the parts add up to 100 marks. (FR-EXM-11, FR-EXM-12, BR-12 to BR-15)</summary>
public class MarkSchemeComponent : AuditableEntity
{
    public int MarkSchemeVersionId { get; set; }

    public MarkSchemeVersion MarkSchemeVersion { get; set; } = null!;

    public MarkComponentType ComponentType { get; set; }

    public decimal MaxMarks { get; set; }

    public byte SortOrder { get; set; }
}
