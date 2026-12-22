using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Faculty.Enums;

namespace UA.Entities.Faculty;

/// <summary>What every faculty and staff member has in common. (FR-FAC-01, FR-FAC-03, FR-FAC-04, FR-FAC-09)</summary>
public class Employee : AuditableEntity
{
    /// <summary>The university's number for the person, the link to the future HR module.</summary>
    public string EmployeeReference { get; set; } = "";

    public int UserAccountId { get; set; }

    public UserAccount UserAccount { get; set; } = null!;

    public string NameEnglish { get; set; } = "";

    /// <summary>Required for faculty; the Facade checks this.</summary>
    public string? NameBangla { get; set; }

    public int? PhotoDocumentId { get; set; }

    public UploadedDocument? PhotoDocument { get; set; }

    /// <summary>The status of the latest history row that has taken effect.</summary>
    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;

    public ICollection<EmployeeStatusHistory> StatusHistory { get; } = [];
}
