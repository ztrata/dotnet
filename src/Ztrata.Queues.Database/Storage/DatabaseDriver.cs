using System.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ztrata.Queues;

/// <summary>
/// Keeps jobs in a table. To work with any database, it reserves a job by updating its row on the condition that nothing has changed,
/// instead of locking it. Times come from the servers' clocks, so those should agree to well within a reservation.
/// </summary>
internal sealed class DatabaseDriver<TContext>(
    IServiceScopeFactory scopes,
    JobSignal signal,
    TimeProvider clock,
    IOptions<DatabaseQueueOptions> options) : IQueueDriver
    where TContext : DbContext
{
    /// <summary>How many jobs to look at, so that servers that want the same one can go on to the next.</summary>
    private const int Candidates = 10;

    private readonly TimeSpan _pollInterval = options.Value.PollInterval;

    public async Task EnqueueAsync(JobMessage job, TimeSpan delay, CancellationToken cancellationToken)
    {
        // Otherwise, the connection could join a transaction of the caller, and the job would be lost if that is rolled back.
        using var noTransaction = new TransactionScope(TransactionScopeOption.Suppress, TransactionScopeAsyncFlowOption.Enabled);
        await using var scope = scopes.CreateAsyncScope();
        var db = GetContext(scope);
        db.Add(QueuedJob.Create(job, signal.GetTimeAfter(delay)));
        await db.SaveChangesAsync(cancellationToken);
        signal.Notify();
    }

    public async Task<JobClaim> ClaimAsync(TimeSpan reservation, CancellationToken cancellationToken)
    {
        try
        {
            return await WaitForClaimAsync(reservation, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException && cancellationToken.IsCancellationRequested)
        {
            // SQL Server's provider has an error of its own for a query that is cancelled.
            throw new OperationCanceledException(exception.Message, exception, cancellationToken);
        }
    }

    public Task<bool> ExtendAsync(JobClaim claim, TimeSpan reservation, CancellationToken cancellationToken)
    {
        var until = signal.GetTimeAfter(reservation);
        return ChangeAsync(claim, job => job.ExecuteUpdateAsync(set => set.SetProperty(row => row.AvailableAt, until), cancellationToken));
    }

    public Task<bool> CompleteAsync(JobClaim claim, CancellationToken cancellationToken) =>
        ChangeAsync(claim, job => job.ExecuteDeleteAsync(cancellationToken));

    public Task<bool> RetryAsync(JobClaim claim, TimeSpan delay, CancellationToken cancellationToken) =>
        PutBackAsync(claim, claim.Job.Attempt + 1, delay, cancellationToken);

    public Task<bool> ReleaseAsync(JobClaim claim, CancellationToken cancellationToken) =>
        PutBackAsync(claim, claim.Job.Attempt, TimeSpan.Zero, cancellationToken);

    public async Task<bool> FailAsync(JobClaim claim, Exception exception, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = GetContext(scope);

        // Contexts that retry on errors only allow a transaction inside of this.
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(
            async token =>
            {
                db.ChangeTracker.Clear();
                await using var transaction = await db.Database.BeginTransactionAsync(token);
                if (await Find(db, claim).ExecuteDeleteAsync(token) == 0)
                {
                    return false;
                }

                db.Add(FailedJob.Create(claim.Job, exception, signal.Now));
                await db.SaveChangesAsync(token);
                await transaction.CommitAsync(token);
                return true;
            },
            cancellationToken);
    }

    public async Task<bool> IsPendingAsync(string id, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await GetContext(scope).Set<QueuedJob>().AnyAsync(job => job.JobId == id, cancellationToken);
    }

    public async Task<QueueBacklog> GetBacklogAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var now = signal.Now;
        var due = await GetContext(scope).Set<QueuedJob>()
            .Where(job => job.AvailableAt <= now)
            .GroupBy(static _ => 1)
            .Select(static jobs => new { Count = jobs.LongCount(), Oldest = jobs.Min(static job => job.AvailableAt) })
            .FirstOrDefaultAsync(cancellationToken);
        return new() { Waiting = due?.Count ?? 0, OldestWait = due is null ? TimeSpan.Zero : now - due.Oldest };
    }

    private static TContext GetContext(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<TContext>();

    private static IQueryable<QueuedJob> Find(TContext db, JobClaim claim)
    {
        var (id, token) = (claim.Job.Id, claim.Token);
        return db.Set<QueuedJob>().Where(job => job.JobId == id && job.Token == token);
    }

    private async Task<JobClaim> WaitForClaimAsync(TimeSpan reservation, CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var changed = signal.Changed;
            var (claim, wait) = await TryClaimAsync(reservation, cancellationToken);
            if (claim is not null)
            {
                return claim;
            }

            try
            {
                if (wait > TimeSpan.Zero)
                {
                    await changed.WaitAsync(wait, clock, cancellationToken);
                }
            }
            catch (TimeoutException)
            {
            }
        }
    }

    /// <summary>Claims a job that is due, or returns how long to wait before looking again.</summary>
    private async Task<(JobClaim? Claim, TimeSpan Wait)> TryClaimAsync(TimeSpan reservation, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var jobs = GetContext(scope).Set<QueuedJob>().AsNoTracking();

        // Only what is in the index. Reading the rest as well could cause deadlocks in SQL Server, because updates lock the row
        // before the index, and this would lock them the other way around.
        var candidates = await jobs
            .OrderBy(static job => job.AvailableAt)
            .ThenBy(static job => job.Id)
            .Select(static job => new { job.Id, job.AvailableAt })
            .Take(Candidates)
            .ToArrayAsync(cancellationToken);

        var now = signal.Now;
        if (candidates.Length == 0 || candidates[0].AvailableAt > now)
        {
            // Timers only count whole milliseconds, so this is rounded up to not wake up too soon.
            var wait = candidates.Length == 0 ? _pollInterval : candidates[0].AvailableAt - now;
            return (null, wait < _pollInterval ? TimeSpan.FromMilliseconds(Math.Ceiling(wait.TotalMilliseconds)) : _pollInterval);
        }

        foreach (var candidate in candidates.TakeWhile(job => job.AvailableAt <= now))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var token = Guid.NewGuid().ToString("N");
            var until = signal.GetTimeAfter(reservation);

            // Whatever happened to the job since, it can be claimed if it is still due.
            // If this were cancelled halfway, it would stay reserved without anyone running it.
            var claimed = await jobs
                .Where(job => job.Id == candidate.Id && job.AvailableAt <= now)
                .ExecuteUpdateAsync(
                    set => set.SetProperty(job => job.Token, token).SetProperty(job => job.AvailableAt, until),
                    CancellationToken.None);
            if (claimed > 0)
            {
                // The update may have waited for a lock until the reservation was over, so that another server can take the job,
                // or already did. If it is still there, it is due again and can be claimed like any other.
                var job = await jobs.SingleOrDefaultAsync(job => job.Id == candidate.Id && job.Token == token, CancellationToken.None);
                if (job is not null && job.AvailableAt > signal.Now)
                {
                    return (new(job.ToMessage(), token) { Waited = now - candidate.AvailableAt }, TimeSpan.Zero);
                }
            }
        }

        // None of them could be kept, mostly because other servers took them, so there may be more.
        return (null, TimeSpan.Zero);
    }

    private async Task<bool> PutBackAsync(JobClaim claim, int attempt, TimeSpan delay, CancellationToken cancellationToken)
    {
        var availableAt = signal.GetTimeAfter(delay);
        var held = await ChangeAsync(claim, job => job.ExecuteUpdateAsync(
            set => set
                .SetProperty(row => row.Token, (string?)null)
                .SetProperty(row => row.Attempt, attempt)
                .SetProperty(row => row.AvailableAt, availableAt),
            cancellationToken));
        signal.Notify();
        return held;
    }

    /// <summary>Changes the job's row if the claim still holds it.</summary>
    private async Task<bool> ChangeAsync(JobClaim claim, Func<IQueryable<QueuedJob>, Task<int>> change)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await change(Find(GetContext(scope), claim)) > 0;
    }
}
