namespace Ztrata.Queues;

/// <summary>
/// Holds jobs in memory, so any that haven't run are lost if the process ends.
/// Reservations don't run out, because a job can't outlive the worker that claimed it.
/// </summary>
internal sealed class InMemoryDriver(TimeProvider clock) : IQueueDriver
{
    /// <summary>Timers can't wait much longer than a month, so longer waits are split up.</summary>
    private const long MaxWait = 24 * 60 * 60 * 1000;

    private readonly Lock _lock = new();
    private readonly Queue<DueJob> _jobs = new();

    /// <summary>Jobs dispatched with a delay that were never tried, ordered by when they are due according to <see cref="Milliseconds"/>.</summary>
    private readonly ScheduledJobs _delayed = new();

    /// <summary>Failed jobs that may not be due yet, in the same order. Unlike delayed jobs, these still run on shutdown.</summary>
    private readonly ScheduledJobs _retries = new();

    /// <summary>The token of the claim for each job, or null if it is waiting.</summary>
    private readonly Dictionary<string, string?> _pending = [];

    private TaskCompletionSource _changed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _closed;

    /// <summary>Only good for comparing, and not affected by changes to the date or time.</summary>
    private long Milliseconds => (long)clock.GetElapsedTime(0).TotalMilliseconds;

    /// <summary>How many jobs have not run: those that could have, including retries, and those whose delay isn't over.</summary>
    public (int Waiting, int Delayed) CountRemaining()
    {
        lock (_lock)
        {
            var due = _delayed.CountDue(Milliseconds);
            return (_jobs.Count + _retries.Count + due, _delayed.Count - due);
        }
    }

    public Task EnqueueAsync(JobMessage job, TimeSpan delay, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            if (_closed)
            {
                throw new InvalidOperationException($"'{job.Name}' cannot be queued because the app has shut down its queue.");
            }

            _pending.Add(job.Id, null);
            if (delay > TimeSpan.Zero)
            {
                _delayed.Enqueue(job, GetDueAt(delay));
            }
            else
            {
                _jobs.Enqueue(new(job, Milliseconds));
            }

            SignalChange();
        }

        return Task.CompletedTask;
    }

    public async Task<JobClaim> ClaimAsync(TimeSpan reservation, CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Task changed;
            var wait = Timeout.InfiniteTimeSpan;
            lock (_lock)
            {
                var now = Milliseconds;
                var hasRetry = _retries.TryPeek(out var due);
                if (hasRetry && due <= now && _retries.TryDequeue(out var retry, out _))
                {
                    return Claim(new(retry, due), now);
                }

                if (TryDequeueNew(now, out var job))
                {
                    return Claim(job, now);
                }

                var next = hasRetry ? due : long.MaxValue;
                if (_delayed.TryPeek(out var delayedDue))
                {
                    next = Math.Min(next, delayedDue);
                }

                if (next < long.MaxValue)
                {
                    wait = TimeSpan.FromMilliseconds(Math.Min(next - now, MaxWait));
                }

                changed = _changed.Task;
            }

            try
            {
                await changed.WaitAsync(wait, clock, cancellationToken);
            }
            catch (TimeoutException)
            {
            }
        }
    }

    /// <summary>Claims a job without waiting. Retries come last, but don't have to be due. Delayed jobs do.</summary>
    public JobClaim? ClaimRemaining()
    {
        lock (_lock)
        {
            var now = Milliseconds;
            if (TryDequeueNew(now, out var job))
            {
                return Claim(job, now);
            }

            return _retries.TryDequeue(out var retry, out var due) ? Claim(new(retry, due), now) : null;
        }
    }

    /// <summary>Rejects any further jobs. Those already queued can still be claimed.</summary>
    public void Close()
    {
        lock (_lock)
        {
            _closed = true;
        }
    }

    public Task<bool> ExtendAsync(JobClaim claim, TimeSpan reservation, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(IsHeld(claim));
        }
    }

    public Task<bool> CompleteAsync(JobClaim claim, CancellationToken cancellationToken) => RemoveAsync(claim);

    public Task<bool> FailAsync(JobClaim claim, Exception exception, CancellationToken cancellationToken) => RemoveAsync(claim);

    public Task<bool> RetryAsync(JobClaim claim, TimeSpan delay, CancellationToken cancellationToken) =>
        PutBackAsync(claim, claim.Job.Next(), delay);

    public Task<bool> ReleaseAsync(JobClaim claim, CancellationToken cancellationToken) =>
        PutBackAsync(claim, claim.Job, TimeSpan.Zero);

    public Task<bool> IsPendingAsync(string id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_pending.ContainsKey(id));
        }
    }

    public Task<QueueBacklog> GetBacklogAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var now = Milliseconds;

            // Each is in the order that jobs were due, so the oldest job is at the front of one of them.
            var oldest = now;
            if (_jobs.TryPeek(out var job))
            {
                oldest = job.DueAt;
            }

            // A job that isn't due yet is later than now, so it changes nothing.
            if (_delayed.TryPeek(out var delayedDue))
            {
                oldest = Math.Min(oldest, delayedDue);
            }

            if (_retries.TryPeek(out var due))
            {
                oldest = Math.Min(oldest, due);
            }

            return Task.FromResult(new QueueBacklog
            {
                Waiting = _jobs.Count + _delayed.CountDue(now) + _retries.CountDue(now),
                OldestWait = TimeSpan.FromMilliseconds(now - oldest),
            });
        }
    }

    /// <summary>Takes the job that has been due the longest out of those that were never tried, so neither kind holds up the other.</summary>
    private bool TryDequeueNew(long now, out DueJob job)
    {
        if (_delayed.TryPeek(out var due)
            && due <= now
            && !(_jobs.TryPeek(out var first) && first.DueAt < due)
            && _delayed.TryDequeue(out var delayed, out _))
        {
            job = new(delayed, due);
            return true;
        }

        return _jobs.TryDequeue(out job);
    }

    private long GetDueAt(TimeSpan delay) => Milliseconds + (long)delay.TotalMilliseconds;

    private JobClaim Claim(DueJob due, long now)
    {
        // During shutdown, a retry can be claimed before it is due.
        var waited = TimeSpan.FromMilliseconds(Math.Max(0, now - due.DueAt));
        var claim = new JobClaim(due.Job, Guid.NewGuid().ToString("N")) { Waited = waited };
        _pending[due.Job.Id] = claim.Token;
        return claim;
    }

    private bool IsHeld(JobClaim claim) => _pending.TryGetValue(claim.Job.Id, out var token) && token == claim.Token;

    private Task<bool> RemoveAsync(JobClaim claim)
    {
        lock (_lock)
        {
            return Task.FromResult(IsHeld(claim) && _pending.Remove(claim.Job.Id));
        }
    }

    private Task<bool> PutBackAsync(JobClaim claim, JobMessage job, TimeSpan delay)
    {
        lock (_lock)
        {
            if (!IsHeld(claim))
            {
                return Task.FromResult(false);
            }

            _pending[job.Id] = null;
            _retries.Enqueue(job, GetDueAt(delay));
            SignalChange();
            return Task.FromResult(true);
        }
    }

    private void SignalChange()
    {
        _changed.TrySetResult();
        _changed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private readonly record struct DueJob(JobMessage Job, long DueAt);
}
