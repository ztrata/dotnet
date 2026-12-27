namespace Ztrata.Queues;

/// <summary>A job that is reserved for one worker.</summary>
/// <param name="Token">Tells this claim apart from others for the same job.</param>
public sealed record JobClaim(JobMessage Job, string Token);
