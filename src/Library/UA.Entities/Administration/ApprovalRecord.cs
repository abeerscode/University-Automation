using UA.Entities.Academics;
using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>One decision taken on paper. (FR-SEC-09, SR-14, BR-41, BR-42)</summary>
public class ApprovalRecord : AuditableEntity
{
    public string ReferenceNo { get; set; } = "";

    public int ApprovalTypeId { get; set; }

    public ApprovalType ApprovalType { get; set; } = null!;

    public int ApprovingBodyId { get; set; }

    public ApprovingBody ApprovingBody { get; set; } = null!;

    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public string? ApproverName { get; set; }

    public DateOnly DecisionDate { get; set; }

    public string Subject { get; set; } = "";

    public int? ScannedDocumentId { get; set; }

    public UploadedDocument? ScannedDocument { get; set; }

    public int? SupersedesId { get; set; }

    public ApprovalRecord? Supersedes { get; set; }

    public string? CorrectionReason { get; set; }

    public bool IsCurrent { get; set; } = true;

    /// <summary>Null only in records made before SEC1a.</summary>
    public ApprovalScope? Scope { get; set; }

    public ICollection<ApprovalRecordDepartment> Departments { get; } = [];

    public ICollection<ApprovalRecordRole> Roles { get; } = [];
}
