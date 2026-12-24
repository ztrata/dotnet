using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ztrata.Queues;

/// <summary>Runs queued jobs one at a time, in the order they were dispatched. Jobs waiting for a retry don't hold up the rest.</summary>
internal sealed partial class QueueWorker(InMemoryQueue queue, IServiceScopeFactory scopes, ILogger<QueueWorker> logger) : BackgroundService
{
    private readonly CancellationTokenSource _stopping = new();

    /// <summary>Failed jobs, ordered by when they are due according to <see cref="Environment.TickCount64"/>.</summary>
    private readonly PriorityQueue<QueuedJob, long> _retries = new();

    /// <summary>
    /// Lets queued jobs finish, and gives those waiting for a retry one last attempt.
    /// If the host's shutdown timeout runs out first, the current job is cancelled.
    /// </summary>
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await _stopping.CancelAsync();
        if (ExecuteTask is { } running)
        {
            await running.WaitAsync(cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        // This is what cancels the token passed to jobs.
        await base.StopAsync(cancellationToken);

        var lost = queue.Jobs.Count + _retries.Count;
        if (lost > 0)
        {
            LogLost(lost);
        }
    }

    public override void Dispose()
    {
        _stopping.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!_stopping.IsCancellationRequested)
        {
            if (TryTakeDueRetry(out var queued) || queue.Jobs.TryRead(out queued))
            {
                await RunAsync(queued, stoppingToken);
            }
            else
            {
                await WaitForWorkAsync();
            }
        }

        // The queue stays open at first, so a job that is finishing can still dispatch another.
        await DrainAsync(stoppingToken);
        queue.Close();
        await DrainAsync(stoppingToken);
    }

    private bool TryTakeDueRetry(out QueuedJob queued)
    {
        if (_retries.TryPeek(out queued, out var due) && due <= Environment.TickCount64)
        {
            _retries.Dequeue();
            return true;
        }

        return false;
    }

    /// <summary>Waits until a job is dispatched, a retry is due or the app is stopping.</summary>
    private async Task WaitForWorkAsync()
    {
        using var wake = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
        if (_retries.TryPeek(out _, out var due))
        {
            wake.CancelAfter(TimeSpan.FromMilliseconds(Math.Max(0, due - Environment.TickCount64)));
        }

        try
        {
            await queue.Jobs.WaitToReadAsync(wake.Token);
        }
        catch (OperationCanceledException) when (wake.IsCancellationRequested)
        {
        }
    }

    /// <summary>Runs everything that is left, without waiting for retries to be due.</summary>
    private async Task DrainAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested
            && (queue.Jobs.TryRead(out var queued) || _retries.TryDequeue(out queued, out _)))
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
            await HandleFailureAsync(queued, exception, cancellationToken);
        }
    }

    private async Task HandleFailureAsync(QueuedJob queued, Exception exception, CancellationToken cancellationToken)
    {
        var (job, handler, attempt) = queued;

        // Retrying during shutdown would use up the remaining attempts without any delay between them.
        if (attempt > handler.Retries || _stopping.IsCancellationRequested)
        {
            LogFailed(exception, handler.JobType, attempt);
            if (handler.FailedAsync is { } failed)
            {
                await RunFailedAsync(job, handler.JobType, failed, exception, cancellationToken);
            }

            return;
        }

        var delay = handler.GetDelay(attempt);
        _retries.Enqueue(queued with { Attempt = attempt + 1 }, Environment.TickCount64 + (long)delay.TotalMilliseconds);
        LogRetrying(exception, handler.JobType, attempt, delay);
    }

    private async Task RunFailedAsync(
        IShouldQueue job,
        Type jobType,
        Func<IShouldQueue, Exception, IServiceProvider, CancellationToken, Task> failed,
        Exception exception,
        CancellationToken cancellationToken)
    {
        try
        {
            // The failed attempt may have left its services in a bad state, so these are new.
            await using var scope = scopes.CreateAsyncScope();
            await failed(job, exception, scope.ServiceProvider, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            LogCancelled(jobType);
        }
        catch (Exception failedException)
        {
            LogFailedAsyncThrew(failedException, jobType);
        }
    }

    // Only the type is logged, because a job's data may be private.
    [LoggerMessage(1, LogLevel.Error, "Job {Job} failed on attempt {Attempt} and will not be retried.")]
    private partial void LogFailed(Exception exception, Type job, int attempt);

    [LoggerMessage(2, LogLevel.Warning, "Job {Job} was cancelled because the app is shutting down.")]
    private partial void LogCancelled(Type job);

    [LoggerMessage(3, LogLevel.Warning, "The app shut down before {Count} queued jobs could run.")]
    private partial void LogLost(int count);

    [LoggerMessage(4, LogLevel.Warning, "Job {Job} failed on attempt {Attempt} and will be retried in {Delay}.")]
    private partial void LogRetrying(Exception exception, Type job, int attempt, TimeSpan delay);

    [LoggerMessage(5, LogLevel.Error, "FailedAsync of job {Job} threw an exception.")]
    private partial void LogFailedAsyncThrew(Exception exception, Type job);
}
