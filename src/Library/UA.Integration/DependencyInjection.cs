using Microsoft.Extensions.DependencyInjection;
using UA.Facade.Interface.Integration;
using UA.Integration.BackgroundJobs;
using UA.Integration.Messaging;
using UA.Integration.Security;

namespace UA.Integration;

public static class DependencyInjection
{
    /// <param name="services">The service collection of the host.</param>
    /// <param name="useFakeAdapters">True in development: messages go to the log, because no provider is chosen yet (Q-02).</param>
    public static IServiceCollection AddUniversityAutomationIntegration(this IServiceCollection services, bool useFakeAdapters)
    {
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IVerificationTokenGenerator, VerificationTokenGenerator>();

        if (useFakeAdapters)
        {
            services.AddSingleton<IEmailSender, LoggingMessageSender>();
            services.AddSingleton<ISmsSender, LoggingMessageSender>();
        }
        else
        {
            services.AddSingleton<IEmailSender, MissingMessageSender>();
            services.AddSingleton<ISmsSender, MissingMessageSender>();
        }

        services.AddHostedService<NotificationQueueJob>();
        return services;
    }
}
