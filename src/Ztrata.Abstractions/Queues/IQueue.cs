namespace Ztrata.Queues;

/// <summary>Accepts jobs to run in the background.</summary>
public interface IQueue
{
    /// <summary>Adds a job to the queue. Completes once the job is queued, not once it has run.</summary>
    Task EnqueueAsync(IShouldQueue job, CancellationToken cancellationToken = default);
}
