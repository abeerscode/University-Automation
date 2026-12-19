using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.Entities.Common;

namespace UA.DataAccess.Data.Configurations.Common;

/// <summary>Maps the key, audit columns and row version the same way for every audited table (docs/database/schema.md).</summary>
public abstract class AuditableEntityConfiguration<T> : IEntityTypeConfiguration<T>
    where T : AuditableEntity
{
    public void Configure(EntityTypeBuilder<T> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.CreatedAt).HasPrecision(0);
        builder.Property(e => e.UpdatedAt).HasPrecision(0);
        builder.Property(e => e.RowVersion).IsRowVersion();

        ConfigureEntity(builder);
    }

    /// <summary>Table name and schema, lengths, indexes, checks and relationships of the entity itself.</summary>
    protected abstract void ConfigureEntity(EntityTypeBuilder<T> builder);
}
