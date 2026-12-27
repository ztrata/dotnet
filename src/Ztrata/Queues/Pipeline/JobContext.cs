namespace Ztrata.Queues;

/// <summary>A job that is about to run.</summary>
/// <param name="Services">The service scope that the job runs in.</param>
public sealed record JobContext(JobMessage Job, IServiceProvider Services, CancellationToken CancellationToken);
