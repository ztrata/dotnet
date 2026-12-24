using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ztrata.Queues;

/// <summary>Runs queued jobs one at a time, in the order they were dispatched.</summary>
internal sealed partial class QueueWorker(InMemoryQueue queue, IServiceScopeFactory scopes, ILogger<QueueWorker> logger) : BackgroundService
{
    private readonly CancellationTokenSource _stopping = new();

    /// <summary>Lets queued jobs finish. If the host's shutdown timeout runs out first, the current job is cancelled.</summary>
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await _stopping.CancelAsync();
        if (ExecuteTask is { } running)
        {
            await running.WaitAsync(cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        // This is what cancels the token passed to jobs.
        await base.StopAsync(cancellationToken);

        if (queue.Jobs.Count is > 0 and var count)
        {
            LogLost(count);
        }
    }

    public override void Dispose()
    {
        _stopping.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (await queue.Jobs.WaitToReadAsync(_stopping.Token))
            {
                await RunQueuedAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (_stopping.IsCancellationRequested)
        {
        }

        // The queue stays open at first, so a job that is finishing can still dispatch another.
        await RunQueuedAsync(stoppingToken);
        queue.Close();
        await RunQueuedAsync(stoppingToken);
    }

    private async Task RunQueuedAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && queue.Jobs.TryRead(out var queued))
        {
            await RunAsync(queued, cancellationToken);
        }
    }

    private async Task RunAsync(QueuedJob queued, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await queued.Handler.HandleAsync(queued.Job, scope.ServiceProvider, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            LogCancelled(queued.Handler.JobType);
        }
        catch (Exception exception)
        {
            LogFailed(exception, queued.Handler.JobType);
        }
    }

    // Only the type is logged, because a job's data may be private.
    [LoggerMessage(1, LogLevel.Error, "Job {Job} failed.")]
    private partial void LogFailed(Exception exception, Type job);

    [LoggerMessage(2, LogLevel.Warning, "Job {Job} was cancelled because the app is shutting down.")]
    private partial void LogCancelled(Type job);

    [LoggerMessage(3, LogLevel.Warning, "The app shut down before {Count} queued jobs could run.")]
    private partial void LogLost(int count);
}
