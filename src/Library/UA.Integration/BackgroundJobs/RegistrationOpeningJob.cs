using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UA.Facade.Interface.Academics;

namespace UA.Integration.BackgroundJobs;

/// <summary>Opens the registrations with their semester dues on the first registration day, and gives them to students who were missed (FR-ACA-08, SR-07, ADR-0007).</summary>
internal sealed partial class RegistrationOpeningJob(IServiceScopeFactory scopeFactory, ILogger<RegistrationOpeningJob> logger) : BackgroundService
{
    /// <summary>How soon a job starts that the Registrar asked for.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(20);
    private const int RunsPerHour = 180;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            var run = 0;
            do
            {
                await OpenAsync(run++ % RunsPerHour == 0, stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The site is stopping.
        }
    }

    private async Task OpenAsync(bool isScheduled, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<IRegistrationOpeningService>().RunAsync(isScheduled, stoppingToken);
            if (result is null)
                return;
            if (result.Made > 0)
                LogMade(result.Made);
            foreach (var problem in result.Problems)
                LogProblem(problem);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailure(exception);
        }
    }

    [LoggerMessage(LogLevel.Information, "{Count} registrations were opened.")]
    private partial void LogMade(int count);

    [LoggerMessage(LogLevel.Warning, "The registrations of a section are not opened. {Problem}")]
    private partial void LogProblem(string problem);

    [LoggerMessage(LogLevel.Error, "The registrations could not be opened; it is tried again.")]
    private partial void LogFailure(Exception exception);
}
