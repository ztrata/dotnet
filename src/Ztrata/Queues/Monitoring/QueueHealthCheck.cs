using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Ztrata.Queues;

/// <param name="monitor">Null if the app has no jobs.</param>
internal sealed class QueueHealthCheck(QueueMonitor? monitor, TimeSpan maxWait) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (monitor is null)
        {
            return HealthCheckResult.Healthy("The app has no jobs.");
        }

        if (!monitor.IsWorkerRunning)
        {
            return new(context.Registration.FailureStatus, "The queue's worker is not running.");
        }

        // If this throws, such as when the driver doesn't answer in time, ASP.NET Core reports it as a failure.
        var backlog = await monitor.GetBacklogAsync(cancellationToken);
        return backlog.OldestWait switch
        {
            null => HealthCheckResult.Healthy("The queue's worker is running. Its driver can't tell how long jobs have waited."),
            { } wait when wait > maxWait => new(
                context.Registration.FailureStatus, $"The oldest job in the queue has waited for {wait:c}, which is longer than {maxWait:c}."),
            _ => HealthCheckResult.Healthy(),
        };
    }
}
