using Ztrata.Tracing;

namespace Ztrata.Queues;

/// <summary>Turns jobs into messages and hands them to the driver.</summary>
internal sealed class JobQueue(
    IQueueDriver driver,
    JobCatalog jobs,
    IEnumerable<IJobMiddleware> middleware,
    JobTracker tracker,
    QueueMonitor monitor) : IQueue, ITrackedQueue
{
    private readonly IJobMiddleware[] _middleware = [.. middleware];

    public Task EnqueueAsync(IShouldQueue job, CancellationToken cancellationToken = default) =>
        DispatchAsync(job, finished: null, cancellationToken);

    public Task EnqueueAsync(IShouldQueue job, Action<JobOutcome> finished, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(finished);
        return DispatchAsync(job, finished, cancellationToken);
    }

    private async Task DispatchAsync(IShouldQueue job, Action<JobOutcome>? finished, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(job);
        var handler = jobs.Find(job.GetType()) ?? throw new InvalidOperationException(
            $"'{job.GetType()}' is not a registered job. Jobs must be declared in the project that calls AddZtrata().");

        var id = Guid.CreateVersion7().ToString("N");
        using (var activity = JobTracing.StartDispatch(id, handler.Name))
        {
            try
            {
                await StoreAsync(new(id, handler.Name, job, CreateDetails(job)), finished, cancellationToken);
            }
            catch (Exception exception)
            {
                JobTracing.SetError(activity, exception);
                monitor.RecordDispatch(handler.Name, exception);
                throw;
            }
        }

        monitor.RecordDispatch(handler.Name);

        if (finished is not null)
        {
            // The job is stored by now, so an error in the callback must not look like it wasn't.
            tracker.Report(tracker.SetStored(id), JobOutcome.Interrupted);
        }
    }

    private async Task StoreAsync(JobMessage message, Action<JobOutcome>? finished, CancellationToken cancellationToken)
    {
        if (finished is null)
        {
            await driver.EnqueueAsync(message, cancellationToken);
            return;
        }

        // Tracking starts first, because the job could finish before EnqueueAsync returns.
        tracker.Add(message.Id, finished);
        try
        {
            await driver.EnqueueAsync(message, cancellationToken);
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
