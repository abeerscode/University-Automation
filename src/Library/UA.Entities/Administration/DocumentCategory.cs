using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The kinds of file, with a size limit. (SR-20, NFR-PRV-01)</summary>
public class DocumentCategory : AuditableEntity
{
    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public int MaxSizeKb { get; set; }

    public bool IsPersonalData { get; set; }

    public ICollection<DocumentCategoryFileType> FileTypes { get; } = [];
}
