using Ztrata.Queues;

namespace Ztrata.Runtime.Tests;

/// <summary>Stands in for a database that several servers share. It only keeps text, never the job objects.</summary>
public sealed class JobStore
{
    public Lock Lock { get; } = new();

    public List<Row> Rows { get; } = [];

    public List<(string Name, string Error)> Failed { get; } = [];

    public sealed class Row
    {
        public required string Id { get; init; }

        public required string Name { get; init; }

        public required string Data { get; init; }

        public required Dictionary<string, string> Details { get; init; }

        public int Attempt { get; set; } = 1;

        public string? Token { get; set; }

        /// <summary>When it is due, or when its reservation runs out.</summary>
        public DateTime AvailableAt { get; set; }
    }
}

/// <summary>A driver that stores jobs, by checking for them often.</summary>
public sealed class StoredDriver(JobStore store) : IQueueDriver
{
    /// <summary>Makes the next claims fail, as if the database were down.</summary>
    public int ClaimErrors { get; set; }

    /// <summary>Makes the next jobs that succeed fail to be saved.</summary>
    public int CompleteErrors { get; set; }

    public Task EnqueueAsync(JobMessage job, CancellationToken cancellationToken)
    {
        var row = new JobStore.Row { Id = job.Id, Name = job.Name, Data = job.Data, Details = new(job.Details) };
        lock (store.Lock)
        {
            store.Rows.Add(row);
        }

        return Task.CompletedTask;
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
                if (store.Rows.Find(static row => row.AvailableAt <= DateTime.UtcNow) is { } row)
                {
                    row.Token = Guid.NewGuid().ToString();
                    row.AvailableAt = DateTime.UtcNow + reservation;
                    return new(new(row.Id, row.Name, row.Data, new Dictionary<string, string>(row.Details), row.Attempt), row.Token);
                }
            }

            await Task.Delay(10, cancellationToken);
        }
    }

    public Task<bool> ExtendAsync(JobClaim claim, TimeSpan reservation, CancellationToken cancellationToken) =>
        Task.FromResult(Change(claim, row => row.AvailableAt = DateTime.UtcNow + reservation));

    public Task<bool> CompleteAsync(JobClaim claim, CancellationToken cancellationToken) => CompleteErrors-- > 0
        ? throw new IOException("The store is down.")
        : ChangeAsync(claim, row => store.Rows.Remove(row));

    public Task<bool> RetryAsync(JobClaim claim, TimeSpan delay, CancellationToken cancellationToken) => ChangeAsync(claim, row =>
    {
        row.Token = null;
        row.Attempt++;
        row.AvailableAt = DateTime.UtcNow + delay;
    });

    public Task<bool> ReleaseAsync(JobClaim claim, CancellationToken cancellationToken) => ChangeAsync(claim, static row =>
    {
        row.Token = null;
        row.AvailableAt = default;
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
