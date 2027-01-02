using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ztrata.Queues;

/// <summary>Removes old failed jobs when the app starts and every hour, on servers that run jobs.</summary>
internal sealed partial class FailedJobCleanup<TContext>(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    IOptions<DatabaseQueueOptions> options,
    IOptions<QueueOptions> queue,
    ILogger<FailedJobCleanup<TContext>> logger) : BackgroundService
    where TContext : DbContext
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!queue.Value.RunJobs || options.Value.KeepFailedJobsFor is not { } time)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var oldest = clock.GetUtcNow().UtcDateTime - time;
                await scope.ServiceProvider.GetRequiredService<TContext>().Set<FailedJob>()
                    .Where(job => job.FailedAt < oldest)
                    .ExecuteDeleteAsync(stoppingToken);
            }
            catch (Exception exception)
            {
                if (!stoppingToken.IsCancellationRequested)
                {
                    LogCleanupFailed(exception, Interval);
                }
            }

            await Task.Delay(Interval, clock, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    [LoggerMessage(1, LogLevel.Warning, "The queue could not remove old failed jobs. It will try again in {Delay}.")]
    private partial void LogCleanupFailed(Exception exception, TimeSpan delay);
}
