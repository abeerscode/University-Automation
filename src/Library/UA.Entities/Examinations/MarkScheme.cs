using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>A kind of mark scheme of a department for a course type. (FR-EXM-11, BR-01, BR-13 to BR-15)</summary>
public class MarkScheme : AuditableEntity
{
    public int DepartmentId { get; set; }

    public Department Department { get; set; } = null!;

    public CourseType CourseType { get; set; }

    public string Name { get; set; } = "";

    /// <summary>Off: not offered for new curricula.</summary>
    public bool IsActive { get; set; } = true;

    public ICollection<MarkSchemeVersion> Versions { get; } = [];
}
