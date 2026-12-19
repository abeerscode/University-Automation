using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The old and new value of each changed field. (FR-SEC-07, NFR-PRV-02)</summary>
public class AuditEntryChange : EntityBase
{
    public int AuditEntryId { get; set; }

    public AuditEntry AuditEntry { get; set; } = null!;

    public string FieldName { get; set; } = "";

    public string? OldValue { get; set; }

    public string? NewValue { get; set; }
}
