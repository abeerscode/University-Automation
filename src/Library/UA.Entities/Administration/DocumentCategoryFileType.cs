using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The file types each category accepts. (SR-20)</summary>
public class DocumentCategoryFileType : AuditableEntity
{
    public int DocumentCategoryId { get; set; }

    public DocumentCategory DocumentCategory { get; set; } = null!;

    public string ContentType { get; set; } = "";

    public bool IsAllowed { get; set; }
}
