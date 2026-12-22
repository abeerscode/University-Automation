using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Faculty.Enums;

namespace UA.Entities.Faculty;

/// <summary>An examiner or committee member from another university. (FR-FAC-06, BR-30, BR-31)</summary>
public class ExternalExaminer : AuditableEntity
{
    /// <summary>The limited account; without an assignment it opens nothing.</summary>
    public int UserAccountId { get; set; }

    public UserAccount UserAccount { get; set; } = null!;

    public string NameEnglish { get; set; } = "";

    public Designation Designation { get; set; }

    public string University { get; set; } = "";

    /// <summary>The department at that university.</summary>
    public string DepartmentName { get; set; } = "";

    /// <summary>Off: not offered for new duties.</summary>
    public bool IsActive { get; set; } = true;
}
