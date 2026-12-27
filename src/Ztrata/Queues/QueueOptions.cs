namespace Ztrata.Queues;

public sealed class QueueOptions
{
    /// <summary>How many jobs can run at once. With more than one, jobs may not run in the order they were dispatched.</summary>
    public int Concurrency { get; set; } = 1;

    /// <summary>
    /// How long a running job is reserved for, which is extended until it finishes. If its server stops,
    /// another one can run the job after this time. Jobs in memory don't need it.
    /// </summary>
    public TimeSpan Reservation { get; set; } = TimeSpan.FromMinutes(1);
}
