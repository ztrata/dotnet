using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging;

namespace Ztrata.Queues;

/// <summary>
/// Reports the queue through .NET's metrics. The names follow OpenTelemetry's conventions for messaging where there are any.
/// Nothing about a job is included except its type.
/// </summary>
internal sealed partial class QueueMonitor
{
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(10);

    /// <summary>In seconds. The defaults of most tools are meant for milliseconds, and jobs can take or wait for hours.</summary>
    private static readonly InstrumentAdvice<double> Seconds = new()
    {
        HistogramBucketBoundaries = [0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60, 300, 900, 3600, 14400],
    };

    private readonly IQueueDriver _driver;
    private readonly TimeProvider _clock;
    private readonly ILogger _logger;
    private readonly Counter<long> _dispatched;
    private readonly Histogram<double> _duration;
    private readonly Histogram<double> _waitTime;

    private readonly Lock _lock = new();
    private Task<QueueBacklog?> _reading = Task.FromResult<QueueBacklog?>(null);
    private QueueBacklog? _last;

    private volatile Task? _worker;
    private int _running;

    public QueueMonitor(IQueueDriver driver, IMeterFactory meters, TimeProvider clock, ILogger<QueueMonitor> logger)
    {
        _driver = driver;
        _clock = clock;
        _logger = logger;

        // The factory belongs to the app and disposes the meter with it.
        var meter = meters.Create("Ztrata");
        _dispatched = meter.CreateCounter<long>(
            "messaging.client.sent.messages", "{message}", "Jobs that were dispatched, including those that could not be queued.");
        _duration = meter.CreateHistogram(
            "messaging.process.duration", "s", "How long each attempt at a job took.", tags: null, Seconds);
        _waitTime = meter.CreateHistogram(
            "ztrata.job.wait_time", "s", "How long jobs were due before they started.", tags: null, Seconds);
        meter.CreateObservableUpDownCounter(
            "ztrata.queue.running_jobs", () => Volatile.Read(ref _running), "{job}", "Jobs that this app is running.");

        // Not an up-down counter, because servers that share a queue report the same jobs, so adding them up would be wrong.
        meter.CreateObservableGauge(
            "ztrata.queue.waiting_jobs",
            () => Measure(ReadBacklog()?.Waiting),
            "{job}",
            "Jobs that are due but have not started.");
        meter.CreateObservableGauge(
            "ztrata.queue.oldest_job.wait_time",
            () => Measure(ReadBacklog()?.OldestWait?.TotalSeconds),
            "s",
            "How long the oldest job that has not started has been due.");
    }

    public bool IsWorkerRunning => _worker is { IsCompleted: false };

    /// <param name="worker">Completes when the worker stops, for whatever reason.</param>
    public void SetWorker(Task? worker) => _worker = worker;

    public void RecordDispatch(string job, Exception? exception = null)
    {
        if (_dispatched.Enabled)
        {
            _dispatched.Add(1, CreateTags("dispatch", job, exception));
        }
    }

    /// <summary>Records that a job is about to run.</summary>
    public void RecordStart(JobClaim claim)
    {
        Interlocked.Increment(ref _running);
        if (claim.Waited is { } waited)
        {
            _waitTime.Record(waited.TotalSeconds, new KeyValuePair<string, object?>("ztrata.job.name", claim.Job.Name));
        }
    }

    /// <summary>Records the end of an attempt. The results are the same as in traces.</summary>
    public void RecordEnd(JobClaim claim, TimeSpan duration, string result, Exception? exception)
    {
        Interlocked.Decrement(ref _running);
        if (_duration.Enabled)
        {
            var tags = CreateTags("run", claim.Job.Name, exception);
            tags.Add("ztrata.job.result", result);
            _duration.Record(duration.TotalSeconds, tags);
        }
    }

    /// <summary>Asks the driver, but doesn't wait forever, even if the driver ignores its cancellation token.</summary>
    /// <exception cref="TimeoutException">The driver didn't answer in time.</exception>
    public async Task<QueueBacklog> GetBacklogAsync(CancellationToken cancellationToken)
    {
        using var timeout = new CancellationTokenSource(ReadTimeout, _clock);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellationToken);
        try
        {
            return await _driver.GetBacklogAsync(stop.Token).WaitAsync(stop.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"The queue's driver did not answer within {ReadTimeout.TotalSeconds} seconds.", exception);
        }
    }

    private static TagList CreateTags(string operation, string job, Exception? exception)
    {
        var tags = new TagList
        {
            { "messaging.system.name", "ztrata" },
            { "messaging.operation.name", operation },
            { "ztrata.job.name", job },
        };
        if (exception is not null)
        {
            tags.Add("error.type", exception.GetType().FullName);
        }

        return tags;
    }

    private static Measurement<T>[] Measure<T>(T? value)
        where T : struct => value is { } known ? [new(known)] : [];

    /// <summary>
    /// Metrics are collected without async, and a driver may have to ask a database. If it doesn't answer straight away,
    /// this returns the previous answer, and the new one is there the next time. Nothing is read unless metrics are collected.
    /// </summary>
    private QueueBacklog? ReadBacklog()
    {
        lock (_lock)
        {
            if (_reading.IsCompleted)
            {
                _last = _reading.Result;
                _reading = ReadBacklogAsync();
            }

            return _reading.IsCompleted ? _reading.Result : _last;
        }
    }

    /// <summary>Never throws. Returns null if the driver can't be read, as an old answer would hide that.</summary>
    private async Task<QueueBacklog?> ReadBacklogAsync()
    {
        try
        {
            return await GetBacklogAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            LogReadFailed(exception);
            return null;
        }
    }

    [LoggerMessage(1, LogLevel.Warning, "The queue could not find out how many jobs are waiting.")]
    private partial void LogReadFailed(Exception exception);
}
