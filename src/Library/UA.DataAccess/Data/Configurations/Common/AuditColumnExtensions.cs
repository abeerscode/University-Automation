using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.Entities.Common;

namespace UA.DataAccess.Data.Configurations.Common;

internal static class AuditColumnExtensions
{
    /// <summary>Maps the audit columns and the row version the same way for every audited table (docs/database/schema.md).</summary>
    public static void HasAuditColumns<T>(this EntityTypeBuilder<T> builder)
        where T : class, IAuditable
    {
        builder.Property(e => e.CreatedAt).HasPrecision(0);
        builder.Property(e => e.UpdatedAt).HasPrecision(0);
        builder.Property(e => e.RowVersion).IsRowVersion();
    }
}
