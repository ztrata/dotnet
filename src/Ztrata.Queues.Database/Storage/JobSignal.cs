using System.Data.Common;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ztrata.Queues;

/// <summary>
/// Tells this server's worker that there may be a new job, so that it doesn't wait for its next check.
/// Missing one only means that the job waits for that check.
/// </summary>
internal sealed class JobSignal(TimeProvider clock) : SaveChangesInterceptor, IDbTransactionInterceptor
{
    private readonly ConditionalWeakTable<DbContext, object> _watched = [];
    private TaskCompletionSource _changed = Create();

    /// <summary>Completes at the next signal. Get it before looking for jobs, as one could be added in between.</summary>
    public Task Changed => Volatile.Read(ref _changed).Task;

    public DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>A delay that is too long to add never ends.</summary>
    public DateTime GetTimeAfter(TimeSpan delay)
    {
        var now = Now;
        return delay < DateTime.MaxValue - now ? now + delay : DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc);
    }

    public void Notify() => Interlocked.Exchange(ref _changed, Create()).TrySetResult();

    /// <summary>
    /// Signals whenever this context saves or commits from now on. Some of those won't have a job,
    /// but telling them apart isn't worth it, as a signal only costs one query.
    /// </summary>
    public void Watch(DbContext db) => _watched.AddOrUpdate(db, this);

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        OnSaved(eventData.Context);
        return result;
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        OnSaved(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData) => OnCommitted(eventData.Context);

    public Task TransactionCommittedAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        OnCommitted(eventData.Context);
        return Task.CompletedTask;
    }

    private static TaskCompletionSource Create() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private void OnSaved(DbContext? db)
    {
        // In a transaction, nobody else can see the job until it is committed.
        if (db?.Database.CurrentTransaction is null)
        {
            OnCommitted(db);
        }
    }

    private void OnCommitted(DbContext? db)
    {
        if (db is not null && _watched.TryGetValue(db, out _))
        {
            Notify();
        }
    }
}
