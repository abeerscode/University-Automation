using Microsoft.Extensions.DependencyInjection;
using UA.DataAccess;
using UA.Facade.Implementation.Administration;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;

namespace UA.Facade;

public static class DependencyInjection
{
    public static IServiceCollection AddUniversityAutomationBusiness(this IServiceCollection services, string connectionString)
    {
        services.AddUniversityAutomationDataAccess(connectionString);

        services.AddScoped<IConfigurationParameterService, ConfigurationParameterService>();
        services.AddScoped<INotificationQueue, NotificationQueue>();
        services.AddScoped<INotificationDispatchService, NotificationDispatchService>();

        services.AddScoped<ISignInService, SignInService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddScoped<IFirstAdministratorService, FirstAdministratorService>();
        return services;
    }
}
