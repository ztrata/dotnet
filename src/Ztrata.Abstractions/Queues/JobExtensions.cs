namespace Ztrata.Queues;

public static class JobExtensions
{
    /// <summary>Adds the job to the queue. Completes once the job is queued, not once it has run.</summary>
    public static Task DispatchAsync(this IShouldQueue job, IQueue queue, CancellationToken cancellationToken = default) =>
        queue.EnqueueAsync(job, cancellationToken);
}
