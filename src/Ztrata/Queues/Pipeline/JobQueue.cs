using Ztrata.Tracing;

namespace Ztrata.Queues;

/// <summary>Turns jobs into messages and hands them to the driver.</summary>
internal sealed class JobQueue(
    IQueueDriver driver,
    JobCatalog jobs,
    IEnumerable<IJobMiddleware> middleware,
    JobTracker tracker,
    QueueMonitor monitor) : IQueue, IJobDispatcher, ITrackedQueue
{
    private readonly IJobMiddleware[] _middleware = [.. middleware];

    public Task EnqueueAsync(IShouldQueue job, CancellationToken cancellationToken = default) =>
        EnqueueAsync(job, TimeSpan.Zero, cancellationToken);

    public Task EnqueueAsync(IShouldQueue job, TimeSpan delay, CancellationToken cancellationToken = default) =>
        DispatchAsync(job, delay, message => driver.EnqueueAsync(message, delay, cancellationToken), cancellationToken);

    public async Task EnqueueAsync(IShouldQueue job, Action<JobOutcome> finished, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(finished);
        var id = await DispatchAsync(job, TimeSpan.Zero, message => StoreTrackedAsync(message, finished, cancellationToken), cancellationToken);

        // The job is stored by now, so an error in the callback must not look like it wasn't.
        tracker.Report(tracker.SetStored(id), JobOutcome.Interrupted);
    }

    public void Dispatch(IShouldQueue job, TimeSpan delay, Action<JobMessage> store)
    {
        ArgumentNullException.ThrowIfNull(store);

        // Nothing in here waits, so the task has already completed.
        DispatchAsync(
            job,
            delay,
            message =>
            {
                store(message);
                return Task.CompletedTask;
            },
            CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <summary>Returns the ID of the job.</summary>
    private async Task<string> DispatchAsync(IShouldQueue job, TimeSpan delay, Func<JobMessage, Task> store, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(job);
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);
        var handler = jobs.Find(job.GetType()) ?? throw new InvalidOperationException(
            $"'{job.GetType()}' is not a registered job. Jobs must be declared in the project that calls AddZtrata().");

        var id = Guid.CreateVersion7().ToString("N");
        using (var activity = JobTracing.StartDispatch(id, handler.Name))
        {
            try
            {
                await store(new(id, handler.Name, job, CreateDetails(job)));
            }
            catch (Exception exception)
            {
                JobTracing.SetError(activity, exception);
                monitor.RecordDispatch(handler.Name, exception);
                throw;
            }
        }

        monitor.RecordDispatch(handler.Name);
        return id;
    }

    private async Task StoreTrackedAsync(JobMessage message, Action<JobOutcome> finished, CancellationToken cancellationToken)
    {
        // Tracking starts first, because the job could finish before EnqueueAsync returns.
        tracker.Add(message.Id, finished);
        try
        {
            await driver.EnqueueAsync(message, TimeSpan.Zero, cancellationToken);
        }
        catch
        {
            tracker.Remove(message.Id);
            throw;
        }
    }

    private Dictionary<string, string> CreateDetails(IShouldQueue job)
    {
        var details = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in _middleware)
        {
            item.OnDispatch(job, details);
        }

        JobTracing.Store(details);
        return details;
    }
}
