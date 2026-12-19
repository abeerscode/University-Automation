using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Data;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Common;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace UA.DataAccess.Tests.Common;

/// <summary>A test-only table, so the shared data-access code is tested without depending on any module schema.</summary>
public class Probe : AuditableEntity
{
    public string Name { get; set; } = "";
}

/// <summary>Maps only <see cref="Probe"/>. It lives in its own database, apart from the migrated one.</summary>
public class ProbeContext(DbContextOptions<UniversityAutomationDbContext> options) : UniversityAutomationDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new ProbeConfiguration());

    private sealed class ProbeConfiguration : AuditableEntityConfiguration<Probe>
    {
        protected override void ConfigureEntity(EntityTypeBuilder<Probe> builder) =>
            builder.ToTable("Probe", "test").Property(e => e.Name).HasMaxLength(100);
    }
}
