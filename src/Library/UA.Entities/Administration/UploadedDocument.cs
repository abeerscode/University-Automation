using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>
/// One stored file; the file itself is in the encrypted file store. (SR-20, FR-SEC-09, NFR-SEC-04, NFR-PRV-01,
/// NFR-PRV-03)
/// </summary>
public class UploadedDocument : AuditableEntity
{
    public int DocumentCategoryId { get; set; }

    public string ContentType { get; set; } = "";

    /// <summary>The allowed combination of category and content type.</summary>
    public DocumentCategoryFileType FileType { get; set; } = null!;

    public string FileName { get; set; } = "";

    public string StorageKey { get; set; } = "";

    public long SizeBytes { get; set; }

    public string Sha256 { get; set; } = "";

    public DateTimeOffset? PurgedAt { get; set; }
}
