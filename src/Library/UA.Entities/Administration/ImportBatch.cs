using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>One uploaded import file and its outcome. (FR-SEC-14, SR-18, SR-24)</summary>
public class ImportBatch : AuditableEntity
{
    public ImportType ImportType { get; set; }

    public int SourceDocumentId { get; set; }

    public UploadedDocument SourceDocument { get; set; } = null!;

    public ImportStatus Status { get; set; }

    public int? TotalRows { get; set; }

    public DateTimeOffset? ImportedAt { get; set; }

    public ICollection<ImportError> Errors { get; } = [];
}
