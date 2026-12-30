using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;
using UA.Entities.Students;

namespace UA.Entities.Examinations;

/// <summary>
/// Every numbered document that the university gives to a student. (FR-EXM-25, FR-WEB-09, FR-STU-18, FR-STU-20, FR-
/// STU-21, BR-42)
/// </summary>
public class IssuedDocument : AuditableEntity
{
    /// <summary>GradeSheet, Transcript, Testimonial, ProvisionalCertificate, OriginalCertificate.</summary>
    public IssuedDocumentType DocumentType { get; set; }

    /// <summary>Printed on the document, never used again.</summary>
    public string DocumentNo { get; set; } = "";

    /// <summary>
    /// 128 random bits in hexadecimal; the QR code holds the address of the verification page with it. Kept readable,
    /// because a reprint needs the same code.
    /// </summary>
    public string QrToken { get; set; } = "";

    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    /// <summary>Denormalized: as printed (FR-WEB-09)</summary>
    public string StudentName { get; set; } = "";

    /// <summary>The same.</summary>
    public string ProgramName { get; set; } = "";

    /// <summary>The same.</summary>
    public decimal? Cgpa { get; set; }

    /// <summary>The same; for the certificates.</summary>
    public string? DegreeName { get; set; }

    /// <summary>The same (BR-25)</summary>
    public bool HasDistinction { get; set; }

    /// <summary>The version behind a grade sheet or transcript.</summary>
    public int? SemesterResultId { get; set; }

    public SemesterResult? SemesterResult { get; set; }

    public DateOnly IssueDate { get; set; }

    /// <summary>The PDF as it was issued.</summary>
    public int? FileDocumentId { get; set; }

    public UploadedDocument? FileDocument { get; set; }

    /// <summary>The earlier document, for a duplicate or a corrected one.</summary>
    public int? ReplacesId { get; set; }

    public IssuedDocument? Replaces { get; set; }

    /// <summary>1: prints "Duplicate" (BR-37)</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>Null: valid.</summary>
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>Not shown on the verification page.</summary>
    public string? RevocationReason { get; set; }
}
