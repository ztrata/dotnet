namespace Ztrata.Queues;

public static class JobExtensions
{
    /// <summary>Adds the job to the queue. Completes once the job is queued, not once it has run.</summary>
    public static Task DispatchAsync(this IShouldQueue job, IQueue queue, CancellationToken cancellationToken = default) =>
        queue.EnqueueAsync(job, cancellationToken);

    /// <summary>
    /// Adds the job to the queue, to run once the delay has passed, or later if the queue is busy.
    /// Jobs in memory are lost if the app stops before then.
    /// </summary>
    /// <param name="delay">How long to wait, counted from now. An error if it is negative.</param>
    public static Task DispatchAsync(this IShouldQueue job, IQueue queue, TimeSpan delay, CancellationToken cancellationToken = default) =>
        queue.EnqueueAsync(job, delay, cancellationToken);
}
