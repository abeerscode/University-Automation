namespace UA.Entities.Common;

/// <summary>Adds the audit columns and the concurrency token. The audit interceptor sets them; services never do.</summary>
public abstract class AuditableEntity : EntityBase, IAuditable
{
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>User ID; null when the system or a background job made the row.</summary>
    public int? CreatedBy { get; set; }

    /// <summary>Null until the first change.</summary>
    public DateTimeOffset? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }

    public byte[] RowVersion { get; set; } = [];
}
