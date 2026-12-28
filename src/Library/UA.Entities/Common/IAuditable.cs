namespace UA.Entities.Common;

/// <summary>
/// The audit columns and the concurrency token. Most tables get them from <see cref="AuditableEntity"/>; a table whose key
/// is not the standard <c>Id</c> (stu.Student, BR-04) implements them itself.
/// </summary>
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; set; }

    int? CreatedBy { get; set; }

    DateTimeOffset? UpdatedAt { get; set; }

    int? UpdatedBy { get; set; }

    byte[] RowVersion { get; set; }
}
