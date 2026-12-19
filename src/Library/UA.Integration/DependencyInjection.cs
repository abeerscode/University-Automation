using Microsoft.Extensions.DependencyInjection;
using UA.Facade.Interface.Integration;
using UA.Integration.Security;

namespace UA.Integration;

public static class DependencyInjection
{
    public static IServiceCollection AddUniversityAutomationIntegration(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        return services;
    }
}
