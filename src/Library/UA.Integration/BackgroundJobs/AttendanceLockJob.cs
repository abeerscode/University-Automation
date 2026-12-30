using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UA.Facade.Interface.Academics;

namespace UA.Integration.BackgroundJobs;

/// <summary>Fixes the attendance standings on the day after the attendance lock; what a problem stopped is tried again every hour (FR-ACA-14, ADR-0007).</summary>
internal sealed partial class AttendanceLockJob(IServiceScopeFactory scopeFactory, ILogger<AttendanceLockJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                await FixAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The site is stopping.
        }
    }

    private async Task FixAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var made = await scope.ServiceProvider.GetRequiredService<IAttendanceLockService>().RunAsync(stoppingToken);
            if (made > 0)
                LogMade(made);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailure(exception);
        }
    }

    [LoggerMessage(LogLevel.Information, "{Count} attendance standings were fixed.")]
    private partial void LogMade(int count);

    [LoggerMessage(LogLevel.Error, "The attendance standings could not be fixed; it is tried again.")]
    private partial void LogFailure(Exception exception);
}
