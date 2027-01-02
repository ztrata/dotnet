using System.Collections.Concurrent;
using System.Threading.Channels;
using Ztrata.Queues;

namespace Ztrata.Mail.Tests;

/// <summary>Keeps jobs only as JSON, as a database would. Retries are due straight away, but their delays are recorded.</summary>
internal sealed class StoredQueue : IQueueDriver
{
    private readonly Channel<JobMessage> _jobs = Channel.CreateUnbounded<JobMessage>();
    private readonly TaskCompletionSource<Exception?> _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ConcurrentQueue<JobMessage> Stored { get; } = [];

    public ConcurrentQueue<TimeSpan> Delays { get; } = [];

    /// <summary>Completes once a job has succeeded, or with its error once it has failed for good.</summary>
    public Task<Exception?> FinishedAsync => _finished.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

    public Task EnqueueAsync(JobMessage job, TimeSpan delay, CancellationToken cancellationToken)
    {
        Stored.Enqueue(Copy(job, job.Attempt));
        _jobs.Writer.TryWrite(Copy(job, job.Attempt));
        return Task.CompletedTask;
    }

    public async Task<JobClaim> ClaimAsync(TimeSpan reservation, CancellationToken cancellationToken) =>
        new(await _jobs.Reader.ReadAsync(cancellationToken), "token");

    public Task<bool> ExtendAsync(JobClaim claim, TimeSpan reservation, CancellationToken cancellationToken) => Task.FromResult(true);

    public Task<bool> CompleteAsync(JobClaim claim, CancellationToken cancellationToken) => Finish(null);

    public Task<bool> FailAsync(JobClaim claim, Exception exception, CancellationToken cancellationToken) => Finish(exception);

    public Task<bool> RetryAsync(JobClaim claim, TimeSpan delay, CancellationToken cancellationToken)
    {
        Delays.Enqueue(delay);
        return Task.FromResult(_jobs.Writer.TryWrite(Copy(claim.Job, claim.Job.Attempt + 1)));
    }

    public Task<bool> ReleaseAsync(JobClaim claim, CancellationToken cancellationToken) =>
        Task.FromResult(_jobs.Writer.TryWrite(claim.Job));

    public Task<bool> IsPendingAsync(string id, CancellationToken cancellationToken) => Task.FromResult(!_finished.Task.IsCompleted);

    private static JobMessage Copy(JobMessage job, int attempt) => new(job.Id, job.Name, job.Data, job.Details, attempt);

    private Task<bool> Finish(Exception? exception)
    {
        _finished.TrySetResult(exception);
        return Task.FromResult(true);
    }
}
