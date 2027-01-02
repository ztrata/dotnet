namespace Ztrata.Queues;

/// <summary>
/// Stores jobs for the queue. Ztrata runs them, and takes care of <c>[Retry]</c> and <c>FailedAsync</c>.
/// To use another driver, register it as a singleton for this interface.
/// </summary>
/// <remarks>
/// Methods can be called at the same time, except that each app only has one call to <see cref="ClaimAsync"/> at once.
/// Methods that take a claim return whether it still held the job. If its reservation ran out and the job was claimed again,
/// they do nothing and return false.
/// </remarks>
public interface IQueueDriver
{
    /// <summary>Adds a job to be claimed after the delay. Completes once it is stored.</summary>
    /// <param name="delay">Zero if the job is due straight away. Never negative.</param>
    Task EnqueueAsync(JobMessage job, TimeSpan delay, CancellationToken cancellationToken);

    /// <summary>
    /// Waits for a job that is due, and reserves it so that nothing else can claim it.
    /// Jobs that were never tried are claimed in the order they became due, which is when they were added plus their delay.
    /// A job that waited for its delay therefore comes before those added after it was due, and after those added before that.
    /// </summary>
    /// <param name="reservation">How long to reserve the job for. After that, it can be claimed again with the same attempt.</param>
    /// <param name="cancellationToken">Stops waiting, which throws an <see cref="OperationCanceledException"/>.</param>
    Task<JobClaim> ClaimAsync(TimeSpan reservation, CancellationToken cancellationToken);

    /// <summary>Reserves a job for longer, counted from now.</summary>
    Task<bool> ExtendAsync(JobClaim claim, TimeSpan reservation, CancellationToken cancellationToken);

    /// <summary>Removes a job that succeeded.</summary>
    Task<bool> CompleteAsync(JobClaim claim, CancellationToken cancellationToken);

    /// <summary>Puts a job back to be claimed after the delay, with its attempt raised by one.</summary>
    Task<bool> RetryAsync(JobClaim claim, TimeSpan delay, CancellationToken cancellationToken);

    /// <summary>Puts back a job that was interrupted, so that it can be claimed again straight away with the same attempt.</summary>
    Task<bool> ReleaseAsync(JobClaim claim, CancellationToken cancellationToken);

    /// <summary>Takes a job that failed for good out of the queue. Drivers that store jobs keep it as failed.</summary>
    Task<bool> FailAsync(JobClaim claim, Exception exception, CancellationToken cancellationToken);

    /// <summary>Whether a job is waiting, running or due for a retry. False once it has succeeded or failed for good.</summary>
    Task<bool> IsPendingAsync(string id, CancellationToken cancellationToken);

    /// <summary>
    /// Finds out how many jobs are waiting and for how long, for metrics and the health check. This can be called often,
    /// so it has to stay fast when the queue is large. Drivers that don't implement it report nothing.
    /// </summary>
    Task<QueueBacklog> GetBacklogAsync(CancellationToken cancellationToken) => Task.FromResult(new QueueBacklog());
}
