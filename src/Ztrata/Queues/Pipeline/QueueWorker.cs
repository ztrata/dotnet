using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ztrata.Tracing;

namespace Ztrata.Queues;

/// <summary>Claims jobs from the driver and runs them, up to a limit at once. Jobs waiting for a retry don't count towards it.</summary>
internal sealed partial class QueueWorker(
    IQueueDriver driver,
    JobCatalog jobs,
    JobTracker tracker,
    QueueMonitor monitor,
    IEnumerable<IJobMiddleware> middleware,
    IOptions<QueueOptions> options,
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<QueueWorker> logger) : BackgroundService
{
    /// <summary>How long the driver gets to record what happened to a job. This also has to work during shutdown.</summary>
    private static readonly TimeSpan SettleTimeout = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan MaxErrorDelay = TimeSpan.FromSeconds(30);

    private readonly CancellationTokenSource _stopping = new();
    private readonly IJobMiddleware[] _middleware = [.. middleware];
    private readonly HashSet<Task> _running = [];
    private readonly int _concurrency = options.Value.Concurrency;
    private readonly TimeSpan _reservation = options.Value.Reservation;

    /// <summary>Set if jobs are lost when the app stops, so as many as possible should run first.</summary>
    private readonly InMemoryDriver? _memory = driver as InMemoryDriver;

    /// <summary>How often to extend reservations and to check on jobs that other servers may have run.</summary>
    private TimeSpan CheckInterval => TimeSpan.FromMilliseconds(Math.Max(1, _reservation.TotalMilliseconds / 3));

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.RunJobs && _memory is not null)
        {
            throw new InvalidOperationException(
                "The queue's RunJobs is off, but its jobs are in memory, so nothing would run them. Use a driver that stores jobs, or turn it on.");
        }

        await base.StartAsync(cancellationToken);
        monitor.SetWorker(ExecuteTask);
    }

    /// <summary>
    /// Lets running jobs finish. Jobs in memory would be lost, so those also get to run, and those waiting for a retry get one last attempt.
    /// Delayed jobs in memory that aren't due are dropped, because running them too soon could be worse.
    /// If the host's shutdown timeout runs out first, running jobs are cancelled.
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

        if (_memory is not null)
        {
            var (waiting, dropped) = _memory.DropDelayed();
            if (waiting > 0)
            {
                LogLost(waiting);
            }

            if (dropped > 0)
            {
                LogDelayedLost(dropped);
            }
        }

        CloseTracker();
    }

    public override void Dispose()
    {
        base.Dispose();
        _stopping.Cancel();
        CloseTracker();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Jobs in memory can't be run by another server.
        var checking = _memory is null ? CheckTrackedJobsAsync() : Task.CompletedTask;

        if (!options.Value.RunJobs)
        {
            await checking;
            return;
        }

        var errors = 0;
        while (!_stopping.IsCancellationRequested)
        {
            await WaitForSlotAsync();
            try
            {
                Start(await driver.ClaimAsync(_reservation, _stopping.Token), stoppingToken);
                errors = 0;
            }
            catch (OperationCanceledException) when (_stopping.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                var delay = TimeSpan.FromSeconds(Math.Min(Math.Pow(2, Math.Min(errors++, 10)), MaxErrorDelay.TotalSeconds));
                LogClaimFailed(exception, delay);
                await Task.Delay(delay, clock, _stopping.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }

        if (_memory is not null)
        {
            // The queue stays open at first, so a job that is finishing can still dispatch another.
            await DrainAsync(_memory, stoppingToken);
            _memory.Close();
            await DrainAsync(_memory, stoppingToken);
        }

        await Task.WhenAll(_running);
        await checking;
    }

    /// <summary>Runs everything that is left in memory, without waiting for retries to be due. Delayed jobs only run if they are.</summary>
    private async Task DrainAsync(InMemoryDriver memory, CancellationToken cancellationToken)
    {
        while (true)
        {
            await WaitForSlotAsync();
            if (!cancellationToken.IsCancellationRequested && memory.ClaimRemaining() is { } claim)
            {
                Start(claim, cancellationToken);
            }
            else if (_running.Count > 0)
            {
                // A job that is still running can add another.
                await Task.WhenAny(_running);
            }
            else
            {
                return;
            }
        }
    }

    private async Task WaitForSlotAsync()
    {
        _running.RemoveWhere(static task => task.IsCompleted);
        while (_running.Count >= _concurrency)
        {
            await Task.WhenAny(_running);
            _running.RemoveWhere(static task => task.IsCompleted);
        }
    }

    /// <summary>Runs the job on another thread, so that one that blocks doesn't hold up the others.</summary>
    private void Start(JobClaim claim, CancellationToken cancellationToken)
    {
        tracker.SetRunning(claim);
        monitor.RecordStart(claim);
        _running.Add(Task.Run(() => RunAsync(claim, cancellationToken), CancellationToken.None));
    }

    /// <summary>Runs a job, then tells the driver and anyone tracking it. Never throws.</summary>
    private async Task RunAsync(JobClaim claim, CancellationToken cancellationToken)
    {
        var started = clock.GetTimestamp();
        JobResult result;
        Settlement settlement;
        using (var activity = JobTracing.StartRun(claim.Job))
        {
            result = await AttemptAsync(claim, cancellationToken);
            if (result.Outcome is null)
            {
                // From here on, another server can finish the job.
                tracker.SetStopped(claim);
            }

            settlement = await SettleAsync(claim, result);
            JobTracing.SetResult(activity, settlement.Result, settlement.Exception);
        }

        monitor.RecordEnd(claim, clock.GetElapsedTime(started), settlement.Result, settlement.Exception);

        if (result.Outcome is { } outcome)
        {
            if (settlement.IsSaved)
            {
                tracker.Report(tracker.Remove(claim.Job.Id), outcome);
            }
            else
            {
                // The job may run again, so it stays tracked until it is known to have finished.
                tracker.SetStopped(claim);
            }
        }
    }

    /// <summary>Runs a job while keeping it reserved.</summary>
    private async Task<JobResult> AttemptAsync(JobClaim claim, CancellationToken cancellationToken)
    {
        using var lost = new CancellationTokenSource();
        using var done = new CancellationTokenSource();
        var extending = ExtendAsync(claim, lost, done.Token);

        JobResult result;
        try
        {
            result = await AttemptAsync(claim.Job, lost.Token, cancellationToken);
        }
        finally
        {
            // This has to stop first. Otherwise, it could find that the claim is gone because the job has just finished.
            await done.CancelAsync();
            await extending;
        }

        // The job may have ignored that it was cancelled, but its result no longer counts.
        return lost.IsCancellationRequested ? JobResult.Lost : result;
    }

    /// <summary>Tells the driver what happened to a job.</summary>
    private async Task<Settlement> SettleAsync(JobClaim claim, JobResult result)
    {
        try
        {
            using var timeout = new CancellationTokenSource(SettleTimeout, clock);
            var held = await (result.Action switch
            {
                JobAction.Complete => driver.CompleteAsync(claim, timeout.Token),
                JobAction.Retry => driver.RetryAsync(claim, result.Delay, timeout.Token),
                JobAction.Release when _memory is null => driver.ReleaseAsync(claim, timeout.Token),
                JobAction.Fail => driver.FailAsync(claim, result.Exception!, timeout.Token),
                _ => Task.FromResult(true),
            });

            if (!held)
            {
                LogClaimLost(claim.Job.Name);
                result = JobResult.Lost;
            }

            return new(held, result.Name, result.Exception);
        }
        catch (Exception exception)
        {
            LogSettleFailed(exception, claim.Job.Name);
            return new(IsSaved: false, "unsaved", exception);
        }
    }

    /// <summary>Keeps the job reserved while it runs.</summary>
    private async Task ExtendAsync(JobClaim claim, CancellationTokenSource lost, CancellationToken done)
    {
        while (true)
        {
            await Task.Delay(CheckInterval, clock, done).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (done.IsCancellationRequested)
            {
                return;
            }

            try
            {
                if (!await driver.ExtendAsync(claim, _reservation, done))
                {
                    LogReservationLost(claim.Job.Name);
                    await lost.CancelAsync();
                    return;
                }
            }
            catch (Exception exception)
            {
                if (!done.IsCancellationRequested)
                {
                    LogExtendFailed(exception, claim.Job.Name);
                }
            }
        }
    }

    /// <param name="lost">Cancelled if another server may have claimed the job.</param>
    /// <param name="stopping">Cancelled if the app has run out of time to shut down.</param>
    private async Task<JobResult> AttemptAsync(JobMessage message, CancellationToken lost, CancellationToken stopping)
    {
        if (jobs.Find(message.Name) is not { } handler)
        {
            LogUnknown(message.Name);
            return JobResult.Failed(new InvalidOperationException($"The app has no job named '{message.Name}'."));
        }

        IShouldQueue job;
        try
        {
            job = message.Read(handler.JobType);
        }
        catch (Exception exception)
        {
            LogUnreadable(exception, handler.JobType);
            return JobResult.Failed(exception);
        }

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(lost, stopping);
        try
        {
            await InvokeAsync(message, services => handler.HandleAsync(job, services, cancellation.Token), cancellation.Token);
            return JobResult.Succeeded;
        }
        catch (Exception) when (lost.IsCancellationRequested)
        {
            return JobResult.Lost;
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            LogCancelled(handler.JobType);
            return JobResult.Interrupted;
        }
        catch (Exception exception)
        {
            // Retrying jobs in memory during shutdown would use up the remaining attempts without any delay between them.
            if (message.Attempt <= handler.Retries
                && !(_memory is not null && _stopping.IsCancellationRequested)
                && CanRetry(handler, exception))
            {
                var delay = handler.GetDelay(message.Attempt);
                LogRetrying(exception, handler.JobType, message.Attempt, delay);
                return JobResult.Retry(delay, exception);
            }

            LogFailed(exception, handler.JobType, message.Attempt);
            return handler.FailedAsync is { } failed
                ? await RunFailedAsync(message, handler.JobType, services => failed(job, exception, services, cancellation.Token), exception, lost, stopping, cancellation.Token)
                : JobResult.Failed(exception);
        }
    }

    /// <summary>Whether trying again could help. If the job's own check throws, it might, and the number of retries still limits it.</summary>
    private bool CanRetry(JobHandler handler, Exception exception)
    {
        try
        {
            return handler.CanRetry?.Invoke(exception) != false;
        }
        catch (Exception checkException)
        {
            LogRetryCheckThrew(checkException, handler.JobType);
            return true;
        }
    }

    private async Task<JobResult> RunFailedAsync(
        JobMessage message,
        Type jobType,
        Func<IServiceProvider, Task> failed,
        Exception exception,
        CancellationToken lost,
        CancellationToken stopping,
        CancellationToken cancellationToken)
    {
        try
        {
            // The failed attempt may have left its services in a bad state, so these are new.
            await InvokeAsync(message, failed, cancellationToken);
        }
        catch (Exception) when (lost.IsCancellationRequested)
        {
            return JobResult.Lost;
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            LogCancelled(jobType);
            return JobResult.Interrupted;
        }
        catch (Exception failedException)
        {
            LogFailedAsyncThrew(failedException, jobType);
        }

        return JobResult.Failed(exception);
    }

    private async Task InvokeAsync(JobMessage message, Func<IServiceProvider, Task> run, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = new JobContext(message, scope.ServiceProvider, cancellationToken);
        var next = () => run(context.Services);
        foreach (var item in _middleware.Reverse())
        {
            var inner = next;
            next = () => item.InvokeAsync(context, inner);
        }

        await next();
    }

    /// <summary>Finds out when jobs that were dispatched here have finished on another server.</summary>
    private async Task CheckTrackedJobsAsync()
    {
        while (true)
        {
            await Task.Delay(CheckInterval, clock, _stopping.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (_stopping.IsCancellationRequested)
            {
                return;
            }

            try
            {
                foreach (var id in tracker.GetWaiting())
                {
                    // The job may have started here in the meantime, which then reports the outcome.
                    if (!await driver.IsPendingAsync(id, _stopping.Token))
                    {
                        tracker.Report(tracker.Remove(id, unlessRunning: true), JobOutcome.FinishedElsewhere);
                    }
                }
            }
            catch (Exception exception)
            {
                if (!_stopping.IsCancellationRequested)
                {
                    LogCheckFailed(exception);
                }
            }
        }
    }

    private void CloseTracker()
    {
        foreach (var finished in tracker.Close())
        {
            tracker.Report(finished, JobOutcome.Interrupted);
        }
    }

    private enum JobAction
    {
        None,
        Complete,
        Retry,
        Release,
        Fail,
    }

    /// <summary>What to tell the driver, and the outcome if the job has finished as far as this app is concerned.</summary>
    private readonly record struct JobResult(JobAction Action, JobOutcome? Outcome, TimeSpan Delay = default, Exception? Exception = null)
    {
        /// <summary>What traces and metrics call it.</summary>
        public string Name => Action switch
        {
            JobAction.Complete => "succeeded",
            JobAction.Retry => "retrying",
            JobAction.Release => "interrupted",
            JobAction.Fail => "failed",
            _ => "lost",
        };

        public static JobResult Succeeded => new(JobAction.Complete, JobOutcome.Succeeded);

        public static JobResult Interrupted => new(JobAction.Release, JobOutcome.Interrupted);

        /// <summary>Another server has the job now, so there is nothing to tell the driver.</summary>
        public static JobResult Lost => new(JobAction.None, null);

        public static JobResult Failed(Exception exception) => new(JobAction.Fail, JobOutcome.Failed, Exception: exception);

        public static JobResult Retry(TimeSpan delay, Exception exception) => new(JobAction.Retry, null, delay, exception);
    }

    /// <summary>How an attempt ended, once the driver was told.</summary>
    /// <param name="IsSaved">False if the driver may not have saved it.</param>
    /// <param name="Result">What traces and metrics call it.</param>
    private readonly record struct Settlement(bool IsSaved, string Result, Exception? Exception);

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

    [LoggerMessage(6, LogLevel.Error, "The queue has a job named {Job}, which the app doesn't have. It was marked as failed.")]
    private partial void LogUnknown(string job);

    [LoggerMessage(7, LogLevel.Error, "Job {Job} could not be read from the queue. It was marked as failed.")]
    private partial void LogUnreadable(Exception exception, Type job);

    [LoggerMessage(8, LogLevel.Error, "The queue could not look for jobs. It will try again in {Delay}.")]
    private partial void LogClaimFailed(Exception exception, TimeSpan delay);

    [LoggerMessage(9, LogLevel.Error, "The queue could not save what happened to job {Job}, so it may run again.")]
    private partial void LogSettleFailed(Exception exception, string job);

    [LoggerMessage(10, LogLevel.Warning, "The queue could not extend the reservation of job {Job}.")]
    private partial void LogExtendFailed(Exception exception, string job);

    [LoggerMessage(11, LogLevel.Warning, "The reservation of job {Job} ran out, so it was cancelled here. Another server can run it.")]
    private partial void LogReservationLost(string job);

    [LoggerMessage(12, LogLevel.Warning, "The queue could not check whether jobs have finished on another server.")]
    private partial void LogCheckFailed(Exception exception);

    [LoggerMessage(13, LogLevel.Warning, "The reservation of job {Job} ran out before it finished here, so it may run again.")]
    private partial void LogClaimLost(string job);

    [LoggerMessage(14, LogLevel.Error, "The check for whether job {Job} can be retried threw an exception, so it counts as one that can.")]
    private partial void LogRetryCheckThrew(Exception exception, Type job);

    [LoggerMessage(15, LogLevel.Warning, "The app shut down before {Count} delayed jobs were due, so they were dropped.")]
    private partial void LogDelayedLost(int count);
}
