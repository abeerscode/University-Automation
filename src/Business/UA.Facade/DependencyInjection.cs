using Microsoft.Extensions.DependencyInjection;
using UA.DataAccess;

namespace UA.Facade;

public static class DependencyInjection
{
    public static IServiceCollection AddUniversityAutomationBusiness(this IServiceCollection services, string connectionString)
    {
        services.AddUniversityAutomationDataAccess(connectionString);
        return services;
    }
}
