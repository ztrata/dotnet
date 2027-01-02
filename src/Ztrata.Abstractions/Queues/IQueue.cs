namespace Ztrata.Queues;

/// <summary>Accepts jobs to run in the background.</summary>
public interface IQueue
{
    /// <summary>Adds a job to the queue. Completes once the job is queued, not once it has run.</summary>
    Task EnqueueAsync(IShouldQueue job, CancellationToken cancellationToken = default);

    /// <summary>Adds a job to the queue that runs once the delay has passed, or later if the queue is busy.</summary>
    /// <param name="delay">How long to wait, counted from now. An error if it is negative.</param>
    Task EnqueueAsync(IShouldQueue job, TimeSpan delay, CancellationToken cancellationToken = default);
}
