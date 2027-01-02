namespace Ztrata.Queues;

public sealed class QueueOptions
{
    /// <summary>How many jobs can run at once. With more than one, jobs may not run in the order they were dispatched.</summary>
    public int Concurrency { get; set; } = 1;

    /// <summary>
    /// Whether this server runs jobs. Turn it off on servers that should only dispatch them, and leave it on for at least one other.
    /// That needs a driver that stores jobs, because nothing else can run those in memory.
    /// </summary>
    public bool RunJobs { get; set; } = true;

    /// <summary>
    /// How long a running job is reserved for, which is extended until it finishes. If its server stops,
    /// another one can run the job after this time. Jobs in memory don't need it.
    /// </summary>
    public TimeSpan Reservation { get; set; } = TimeSpan.FromMinutes(1);
}
