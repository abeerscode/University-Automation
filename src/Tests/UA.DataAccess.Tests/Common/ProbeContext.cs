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
    /// <summary>
    /// The inherited sets of the module tables have no configuration here, and some of them (two links between the same
    /// tables) cannot be mapped by convention. The probe needs only the administration tables, so the others are left out.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ProbeConfiguration());

        var moduleTables = typeof(UniversityAutomationDbContext).GetProperties()
            .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
            .Select(p => p.PropertyType.GetGenericArguments()[0])
            .Where(t => t != typeof(Entities.Academics.Department) && t.Namespace != typeof(Entities.Administration.UserAccount).Namespace);
        foreach (var table in moduleTables)
            modelBuilder.Ignore(table);

        // As in the real model, nothing cascades: two links between the same tables would be refused otherwise.
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetForeignKeys()))
            foreignKey.DeleteBehavior = DeleteBehavior.NoAction;
    }

    private sealed class ProbeConfiguration : AuditableEntityConfiguration<Probe>
    {
        protected override void ConfigureEntity(EntityTypeBuilder<Probe> builder) =>
            builder.ToTable("Probe", "test").Property(e => e.Name).HasMaxLength(100);
    }
}
