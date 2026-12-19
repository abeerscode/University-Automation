using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UA.DataAccess.Data;

namespace UA.DataAccess;

public static class DependencyInjection
{
    public static IServiceCollection AddUniversityAutomationDataAccess(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<UniversityAutomationDbContext>(options => options.UseSqlServer(connectionString));
        return services;
    }
}
