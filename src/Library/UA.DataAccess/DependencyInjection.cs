using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using UA.DataAccess.Data;
using UA.DataAccess.Data.Interceptors;
using UA.DataAccess.Implementation.Common;
using UA.DataAccess.Interface.Common;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.DataAccess;

public static class DependencyInjection
{
    /// <summary>The host must also register <see cref="ICurrentUser"/>.</summary>
    public static IServiceCollection AddUniversityAutomationDataAccess(this IServiceCollection services, string connectionString)
    {
        services.TryAddSingleton<IClock>(_ => new DhakaClock());
        services.AddScoped<AuditContext>();
        services.AddScoped<AuditInterceptor>();
        services.AddSingleton<NoHardDeleteInterceptor>();
        services.AddDbContext<UniversityAutomationDbContext>((provider, options) => options
            .UseSqlServer(connectionString)
            .AddInterceptors(
                provider.GetRequiredService<NoHardDeleteInterceptor>(),
                provider.GetRequiredService<AuditInterceptor>()));

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped(typeof(IDraftLineRepository<>), typeof(DraftLineRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IDatabaseBackup>(_ => new SqlServerBackup(connectionString));
        return services;
    }
}
