namespace Ztrata.Queues;

/// <summary>
/// The jobs that are due but that nothing has claimed yet. Jobs with a delay only count once it is over.
/// Drivers leave out what they can't tell, or what would be slow to find out.
/// </summary>
public sealed record QueueBacklog
{
    /// <summary>How many jobs are waiting, or null if the driver can't tell.</summary>
    public long? Waiting { get; init; }

    /// <summary>How long the oldest job has waited since it was due. Zero if none are waiting, or null if the driver can't tell.</summary>
    public TimeSpan? OldestWait { get; init; }
}
