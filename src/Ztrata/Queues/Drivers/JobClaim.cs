namespace Ztrata.Queues;

/// <summary>A job that is reserved for one worker.</summary>
/// <param name="Token">Tells this claim apart from others for the same job.</param>
public sealed record JobClaim(JobMessage Job, string Token)
{
    /// <summary>How long the job had been due when it was claimed, not counting any delay before its first attempt or a retry. Null if the driver can't tell.</summary>
    public TimeSpan? Waited { get; init; }
}
