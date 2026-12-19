using Microsoft.EntityFrameworkCore;

namespace UA.DataAccess.Data;

public class UniversityAutomationDbContext(DbContextOptions<UniversityAutomationDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(UniversityAutomationDbContext).Assembly);
    }
}
