using UA.Facade.Interface.Administration;

namespace UA.Web.UI.Infrastructure.Security;

internal static partial class FirstAdministratorStartup
{
    /// <summary>Makes the first System Administrator from environment variables when there is none (FR-SEC-04).</summary>
    public static async Task EnsureFirstAdministratorAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        if (!await scope.ServiceProvider.GetRequiredService<IFirstAdministratorService>().EnsureExistsAsync())
            LogMissing(app.Logger);
    }

    [LoggerMessage(LogLevel.Warning,
        "There is no System Administrator. Set FirstAdministrator__UserName (a name not in use) and FirstAdministrator__Password and start the site again.")]
    private static partial void LogMissing(ILogger logger);
}
