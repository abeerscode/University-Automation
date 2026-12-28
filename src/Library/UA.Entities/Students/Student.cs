using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Students.Enums;

namespace UA.Entities.Students;

/// <summary>
/// One admitted student, of any status. The email and the phone are those of the account. (FR-STU-01, FR-STU-02, FR-STU-05,
/// FR-STU-16, FR-STU-17, FR-SEC-14, BR-02, BR-04, NFR-PRV-02)
/// </summary>
public class Student : IAuditable
{
    /// <summary>Admission year (2 digits), intake (1), department code (2), roll (3). Never changes (BR-04).</summary>
    public string StudentId { get; set; } = "";

    public int UserAccountId { get; set; }

    public UserAccount UserAccount { get; set; } = null!;

    /// <summary>Never changes: the 7 years (BR-02) and the merit position (BR-26) count from it.</summary>
    public int AdmissionBatchId { get; set; }

    public Batch AdmissionBatch { get; set; } = null!;

    /// <summary>The section of the placement in force. The current batch, program and curriculum follow from it.</summary>
    public int SectionId { get; set; }

    public Section Section { get; set; } = null!;

    /// <summary>The status in force in the status history.</summary>
    public StudentStatus Status { get; set; } = StudentStatus.Active;

    public DateOnly AdmissionDate { get; set; }

    /// <summary>Readmissions before go-live. Without a default: the import must give the number, the admission writes 0.</summary>
    public required byte EarlierReadmissions { get; set; }

    /// <summary>As on the SSC certificate.</summary>
    public string NameEnglish { get; set; } = "";

    public string? NameBangla { get; set; }

    public string FatherName { get; set; } = "";

    public string MotherName { get; set; } = "";

    public DateOnly DateOfBirth { get; set; }

    public required Gender Gender { get; set; }

    public string Nationality { get; set; } = "Bangladeshi";

    /// <summary>A+, A-, B+, B-, AB+, AB-, O+ or O-.</summary>
    public string? BloodGroup { get; set; }

    public IdentityNumberType? IdentityNumberType { get; set; }

    /// <summary>
    /// The NID or birth registration number: key version (1 byte), nonce (12), encrypted number, tag (16), AES-256-GCM
    /// (NFR-PRV-02).
    /// </summary>
    public byte[]? IdentityNumberCiphertext { get; set; }

    public string? PresentAddress { get; set; }

    public string? PermanentAddress { get; set; }

    public string? GuardianName { get; set; }

    public string? GuardianRelation { get; set; }

    public string? GuardianMobile { get; set; }

    public string? EmergencyContactName { get; set; }

    public string? EmergencyContactRelation { get; set; }

    public string? EmergencyContactMobile { get; set; }

    public int? PhotoDocumentId { get; set; }

    public UploadedDocument? PhotoDocument { get; set; }

    public int? SignatureDocumentId { get; set; }

    public UploadedDocument? SignatureDocument { get; set; }

    /// <summary>Set for a migrated student, the only one who may have gaps in the data.</summary>
    public int? ImportBatchId { get; set; }

    public ImportBatch? ImportBatch { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public int? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public ICollection<StudentStatusHistory> StatusHistory { get; } = [];

    public ICollection<StudentPlacement> Placements { get; } = [];

    public ICollection<StudentPriorExam> PriorExams { get; } = [];

    public ICollection<StudentDocument> Documents { get; } = [];

    public ICollection<StudentRecordChange> RecordChanges { get; } = [];
}
