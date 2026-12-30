using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>
/// Days on which a student is excused on a medical certificate. (FR-ACA-13, BR-10, BR-41, BR-43, UR-20, UR-23)
/// </summary>
public class ExcusedAbsence : AuditableEntity
{
    /// <summary>Gives the student and the semester.</summary>
    public int RegistrationId { get; set; }

    public Registration Registration { get; set; } = null!;

    public DateOnly FromDate { get; set; }

    /// <summary>The last day.</summary>
    public DateOnly ToDate { get; set; }

    /// <summary>Category MedicalCertificate.</summary>
    public int CertificateDocumentId { get; set; }

    public UploadedDocument CertificateDocument { get; set; } = null!;

    /// <summary>Name of the university medical officer who endorsed the certificate (BR-10)</summary>
    public string EndorsedBy { get; set; } = "";

    public DateOnly EndorsedOn { get; set; }

    /// <summary>
    /// Requested, Approved, Refused, Withdrawn (by the Coordinator before the decision), Revoked (a wrong approval)
    /// </summary>
    public ExcusedAbsenceStatus Status { get; set; }

    /// <summary>Type EXA; required once Approved (BR-41)</summary>
    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    /// <summary>The Chairman.</summary>
    public int? DecidedBy { get; set; }

    public UserAccount? DecidedByUser { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }

    /// <summary>Required when Refused.</summary>
    public string? DecisionReason { get; set; }

    /// <summary>The Chairman.</summary>
    public int? RevokedBy { get; set; }

    public UserAccount? RevokedByUser { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public string? RevocationReason { get; set; }

    /// <summary>The revoked row that this one replaces (BR-41, BR-42)</summary>
    public int? CorrectsId { get; set; }

    public ExcusedAbsence? Corrects { get; set; }
}
