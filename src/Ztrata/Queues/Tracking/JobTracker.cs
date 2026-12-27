using Microsoft.Extensions.Logging;

namespace Ztrata.Queues;

/// <summary>Remembers who to tell when a job has finished.</summary>
internal sealed partial class JobTracker(ILogger<JobTracker> logger)
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, Entry> _entries = [];
    private bool _closed;

    /// <summary>Starts tracking a job that is about to be stored.</summary>
    public void Add(string id, Action<JobOutcome> finished)
    {
        lock (_lock)
        {
            _entries.Add(id, new(finished));
        }
    }

    /// <summary>
    /// Records that the driver has the job. Before that, not finding it there doesn't mean that it finished.
    /// If the app shut down in the meantime, this stops tracking the job and returns what to call.
    /// </summary>
    public Action<JobOutcome>? SetStored(string id)
    {
        lock (_lock)
        {
            if (!_entries.TryGetValue(id, out var entry))
            {
                return null;
            }

            entry.IsStored = true;
            return _closed && _entries.Remove(id) ? entry.Finished : null;
        }
    }

    /// <summary>Records that the job is running in this app, which then reports the outcome itself.</summary>
    public void SetRunning(JobClaim claim)
    {
        lock (_lock)
        {
            if (_entries.TryGetValue(claim.Job.Id, out var entry))
            {
                entry.RunningToken = claim.Token;
            }
        }
    }

    /// <summary>Records that a claim is over. Does nothing if this app has claimed the job again since.</summary>
    public void SetStopped(JobClaim claim)
    {
        lock (_lock)
        {
            if (_entries.TryGetValue(claim.Job.Id, out var entry) && entry.RunningToken == claim.Token)
            {
                entry.RunningToken = null;
            }
        }
    }

    /// <summary>Jobs that another server could be running.</summary>
    public string[] GetWaiting()
    {
        lock (_lock)
        {
            return [.. _entries.Where(static entry => entry.Value is { IsStored: true, RunningToken: null }).Select(static entry => entry.Key)];
        }
    }

    /// <summary>Stops tracking a job, and returns what to call.</summary>
    public Action<JobOutcome>? Remove(string id, bool unlessRunning = false)
    {
        lock (_lock)
        {
            return _entries.TryGetValue(id, out var entry) && !(unlessRunning && entry.RunningToken is not null) && _entries.Remove(id)
                ? entry.Finished
                : null;
        }
    }

    /// <summary>
    /// Stops tracking everything the driver has, and returns what to call.
    /// Jobs that are still being stored are left to <see cref="SetStored"/>, as that could fail.
    /// </summary>
    public Action<JobOutcome>[] Close()
    {
        lock (_lock)
        {
            _closed = true;
            var stored = _entries.Where(static entry => entry.Value.IsStored).ToArray();
            foreach (var (id, _) in stored)
            {
                _entries.Remove(id);
            }

            return [.. stored.Select(static entry => entry.Value.Finished)];
        }
    }

    /// <summary>Tells the code that is tracking a job. Never throws.</summary>
    public void Report(Action<JobOutcome>? finished, JobOutcome outcome)
    {
        try
        {
            finished?.Invoke(outcome);
        }
        catch (Exception exception)
        {
            LogReportFailed(exception);
        }
    }

    [LoggerMessage(1, LogLevel.Error, "Code that was told about a finished job threw an exception.")]
    private partial void LogReportFailed(Exception exception);

    private sealed class Entry(Action<JobOutcome> finished)
    {
        public Action<JobOutcome> Finished { get; } = finished;

        public bool IsStored { get; set; }

        /// <summary>The claim that this app is running the job for, if any.</summary>
        public string? RunningToken { get; set; }
    }
}
