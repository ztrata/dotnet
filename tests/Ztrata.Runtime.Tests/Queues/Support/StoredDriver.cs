using Ztrata.Queues;

namespace Ztrata.Runtime.Tests;

/// <summary>A driver that stores jobs, by checking for them often.</summary>
public sealed class StoredDriver(JobStore store) : IQueueDriver
{
    /// <summary>Makes the next claims fail, as if the database were down.</summary>
    public int ClaimErrors { get; set; }

    /// <summary>Makes the next jobs that succeed fail to be saved.</summary>
    public int CompleteErrors { get; set; }

    /// <summary>Runs before a job is stored.</summary>
    public Func<Task>? Storing { get; set; }

    /// <summary>Runs before and after a job that succeeded is removed.</summary>
    public Func<JobClaim, bool, Task>? Completing { get; set; }

    /// <summary>Whether it can tell how many jobs are waiting.</summary>
    public bool ReportsBacklog { get; set; } = true;

    /// <summary>Runs before waiting jobs are counted.</summary>
    public Func<Task>? ReadingBacklog { get; set; }

    public async Task EnqueueAsync(JobMessage job, TimeSpan delay, CancellationToken cancellationToken)
    {
        if (Storing is { } storing)
        {
            await storing();
        }

        var row = new JobStore.Row { Id = job.Id, Name = job.Name, Data = job.Data, Details = new(job.Details), AvailableAt = store.Now + delay };
        lock (store.Lock)
        {
            store.Rows.Add(row);
        }
    }

    public async Task<JobClaim> ClaimAsync(TimeSpan reservation, CancellationToken cancellationToken)
    {
        if (ClaimErrors > 0)
        {
            ClaimErrors--;
            throw new IOException("The store is down.");
        }

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (store.Lock)
            {
                if (store.Rows.Where(row => row.AvailableAt <= store.Now).MinBy(static row => row.AvailableAt) is { } row)
                {
                    var waited = store.Now - row.AvailableAt;
                    row.Token = Guid.NewGuid().ToString();
                    row.AvailableAt = store.Now + reservation;
                    return new(new(row.Id, row.Name, row.Data, new Dictionary<string, string>(row.Details), row.Attempt), row.Token) { Waited = waited };
                }
            }

            await Task.Delay(10, cancellationToken);
        }
    }

    public Task<bool> ExtendAsync(JobClaim claim, TimeSpan reservation, CancellationToken cancellationToken) =>
        Task.FromResult(Change(claim, row => row.AvailableAt = store.Now + reservation));

    public async Task<bool> CompleteAsync(JobClaim claim, CancellationToken cancellationToken)
    {
        if (CompleteErrors > 0)
        {
            CompleteErrors--;
            throw new IOException("The store is down.");
        }

        await (Completing?.Invoke(claim, false) ?? Task.CompletedTask);
        var held = Change(claim, row => store.Rows.Remove(row));
        await (Completing?.Invoke(claim, true) ?? Task.CompletedTask);
        return held;
    }

    public Task<bool> RetryAsync(JobClaim claim, TimeSpan delay, CancellationToken cancellationToken) => ChangeAsync(claim, row =>
    {
        row.Token = null;
        row.Attempt++;
        row.AvailableAt = store.Now + delay;
    });

    public Task<bool> ReleaseAsync(JobClaim claim, CancellationToken cancellationToken) => ChangeAsync(claim, row =>
    {
        row.Token = null;
        row.AvailableAt = store.Now;
    });

    public Task<bool> FailAsync(JobClaim claim, Exception exception, CancellationToken cancellationToken) => ChangeAsync(claim, row =>
    {
        store.Rows.Remove(row);
        store.Failed.Add((row.Name, exception.Message));
    });

    public Task<bool> IsPendingAsync(string id, CancellationToken cancellationToken)
    {
        lock (store.Lock)
        {
            return Task.FromResult(store.Rows.Exists(row => row.Id == id));
        }
    }

    public async Task<QueueBacklog> GetBacklogAsync(CancellationToken cancellationToken)
    {
        if (!ReportsBacklog)
        {
            return new();
        }

        await (ReadingBacklog?.Invoke() ?? Task.CompletedTask);
        lock (store.Lock)
        {
            var now = store.Now;
            var due = store.Rows.Where(row => row.AvailableAt <= now).Select(static row => row.AvailableAt).ToArray();
            return new() { Waiting = due.Length, OldestWait = due.Length > 0 ? now - due.Min() : TimeSpan.Zero };
        }
    }

    private Task<bool> ChangeAsync(JobClaim claim, Action<JobStore.Row> change) => Task.FromResult(Change(claim, change));

    private bool Change(JobClaim claim, Action<JobStore.Row> change)
    {
        lock (store.Lock)
        {
            if (store.Rows.Find(row => row.Id == claim.Job.Id && row.Token == claim.Token) is not { } row)
            {
                return false;
            }

            change(row);
            return true;
        }
    }
}
