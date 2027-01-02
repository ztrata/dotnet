namespace Ztrata.Queues;

/// <summary>Settings for a queue that keeps its jobs in a database.</summary>
public sealed class DatabaseQueueOptions
{
    /// <summary>
    /// How often to check for jobs that other servers dispatched, which is the longest they wait if this server isn't busy.
    /// Jobs that this server dispatched start without waiting for it.
    /// </summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>How long to keep jobs that failed for good. They are kept forever if this is null, which is the default.</summary>
    public TimeSpan? KeepFailedJobsFor { get; set; }
}
