using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Students;

/// <summary>A certificate scan or another uploaded document of a student. (FR-STU-01, SR-20, NFR-PRV-01)</summary>
public class StudentDocument : AuditableEntity
{
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    public int UploadedDocumentId { get; set; }

    public UploadedDocument UploadedDocument { get; set; } = null!;

    public string Title { get; set; } = "";

    /// <summary>Off for a file added by mistake.</summary>
    public bool IsActive { get; set; } = true;
}
