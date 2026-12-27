using Microsoft.Extensions.Logging;

namespace Ztrata.Queues;

/// <summary>Remembers who to tell when a job has finished.</summary>
internal sealed partial class JobTracker(ILogger<JobTracker> logger)
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, Entry> _entries = [];
    private bool _closed;

    /// <summary>Returns false if the app has shut down, so nothing would be told.</summary>
    public bool TryAdd(string id, Action<JobOutcome> finished)
    {
        lock (_lock)
        {
            return !_closed && _entries.TryAdd(id, new(finished));
        }
    }

    /// <summary>Records that the driver has the job. Before that, not finding it there doesn't mean that it finished.</summary>
    public void SetStored(string id)
    {
        lock (_lock)
        {
            if (_entries.TryGetValue(id, out var entry))
            {
                entry.IsStored = true;
            }
        }
    }

    /// <summary>Records whether the job is running in this app, which then reports the outcome itself.</summary>
    public void SetRunning(string id, bool running)
    {
        lock (_lock)
        {
            if (_entries.TryGetValue(id, out var entry))
            {
                entry.IsRunning = running;
            }
        }
    }

    /// <summary>Jobs that another server could be running.</summary>
    public string[] GetWaiting()
    {
        lock (_lock)
        {
            return [.. _entries.Where(static entry => entry.Value is { IsStored: true, IsRunning: false }).Select(static entry => entry.Key)];
        }
    }

    /// <summary>Stops tracking a job, and returns what to call.</summary>
    public Action<JobOutcome>? Remove(string id, bool unlessRunning = false)
    {
        lock (_lock)
        {
            return _entries.TryGetValue(id, out var entry) && !(unlessRunning && entry.IsRunning) && _entries.Remove(id)
                ? entry.Finished
                : null;
        }
    }

    /// <summary>Stops tracking everything, and returns what to call.</summary>
    public Action<JobOutcome>[] Close()
    {
        lock (_lock)
        {
            _closed = true;
            Action<JobOutcome>[] finished = [.. _entries.Values.Select(static entry => entry.Finished)];
            _entries.Clear();
            return finished;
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

        public bool IsRunning { get; set; }
    }
}
