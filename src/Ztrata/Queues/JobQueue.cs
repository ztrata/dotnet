namespace Ztrata.Queues;

/// <summary>Turns jobs into messages and hands them to the driver.</summary>
internal sealed class JobQueue(IQueueDriver driver, JobCatalog jobs, IEnumerable<IJobMiddleware> middleware, JobTracker tracker) : IQueue, ITrackedQueue
{
    private readonly IJobMiddleware[] _middleware = [.. middleware];

    public Task EnqueueAsync(IShouldQueue job, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return driver.EnqueueAsync(CreateMessage(job), cancellationToken);
    }

    public async Task EnqueueAsync(IShouldQueue job, Action<JobOutcome> finished, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(finished);
        cancellationToken.ThrowIfCancellationRequested();

        // Tracking starts first, because the job could finish before EnqueueAsync returns.
        var message = CreateMessage(job);
        var tracked = tracker.TryAdd(message.Id, finished);
        try
        {
            await driver.EnqueueAsync(message, cancellationToken);
        }
        catch
        {
            tracker.Remove(message.Id);
            throw;
        }

        if (tracked)
        {
            tracker.SetStored(message.Id);
        }
        else
        {
            // The job is stored by now, so an error here must not look like it wasn't.
            tracker.Report(finished, JobOutcome.Interrupted);
        }
    }

    private JobMessage CreateMessage(IShouldQueue job)
    {
        ArgumentNullException.ThrowIfNull(job);
        var handler = jobs.Find(job.GetType()) ?? throw new InvalidOperationException(
            $"'{job.GetType()}' is not a registered job. Jobs must be declared in the project that calls AddZtrata().");

        var details = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in _middleware)
        {
            item.OnDispatch(job, details);
        }

        return new(Guid.CreateVersion7().ToString("N"), handler.Name, job, details);
    }
}
