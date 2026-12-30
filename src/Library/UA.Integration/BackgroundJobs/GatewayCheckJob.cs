using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UA.Facade.Interface.Finance;

namespace UA.Integration.BackgroundJobs;

/// <summary>Asks the gateway about payments that got no final answer (NFR-INT-03, ADR-0007). The Facade decides which are due.</summary>
internal sealed partial class GatewayCheckJob(IServiceScopeFactory scopeFactory, ILogger<GatewayCheckJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await CheckAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The site is stopping.
        }
    }

    private async Task CheckAsync(CancellationToken stoppingToken)
    {
        try
        {
            IReadOnlyList<int> due;
            await using (var scope = scopeFactory.CreateAsyncScope())
                due = await scope.ServiceProvider.GetRequiredService<IGatewayCheckService>().FindDueAsync(stoppingToken);
            foreach (var id in due)
                await CheckAsync(id, stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailure(exception);
        }
    }

    /// <summary>One payment that fails does not stop the others.</summary>
    private async Task CheckAsync(int id, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IGatewayCheckService>().CheckAsync(id, stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailure(exception);
        }
    }

    [LoggerMessage(LogLevel.Error, "Open online payments could not be checked with the gateway; it is tried again.")]
    private partial void LogFailure(Exception exception);
}
