using System.Collections.Concurrent;
using System.Diagnostics;

namespace Ztrata.Runtime.Tests.Tracing;

/// <summary>
/// Listens as an OpenTelemetry tool would. Tests that run at the same time are recorded too,
/// so each one looks for its own trace.
/// </summary>
public sealed class TraceRecorder : IDisposable
{
    private static readonly ActivitySource Source = new("Tests");

    private readonly ConcurrentQueue<Activity> _finished = new();
    private readonly ActivityListener _listener;

    public TraceRecorder()
    {
        _listener = new()
        {
            ShouldListenTo = static source => source.Name is "Tests" or "Ztrata" or "Microsoft.AspNetCore",
            Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = _finished.Enqueue,
        };
        ActivitySource.AddActivityListener(_listener);
    }

    /// <summary>Starts a trace of its own, which stands in for a request.</summary>
    public static Activity Start()
    {
        Activity.Current = null;
        return Source.StartActivity("request")!;
    }

    public Activity[] InTrace(ActivityTraceId trace, string operation) =>
        [.. _finished.Where(activity => activity.TraceId == trace && activity.OperationName.StartsWith(operation, StringComparison.Ordinal))];

    /// <summary>Waits for runs that are linked to a dispatch.</summary>
    public async Task<Activity[]> RunsOfAsync(Activity dispatch, int count, CancellationToken token)
    {
        while (true)
        {
            var runs = _finished.Where(activity => activity.Links.Any(link => link.Context.SpanId == dispatch.SpanId)).ToArray();
            if (runs.Length >= count)
            {
                return runs;
            }

            await Task.Delay(5, token);
        }
    }

    /// <summary>Everything that a tool would receive.</summary>
    public static string Dump(Activity activity) => string.Join('\n',
    [
        activity.DisplayName,
        activity.StatusDescription,
        .. activity.TagObjects.Select(static tag => $"{tag.Key}={tag.Value}"),
        .. activity.Events.SelectMany(static item => item.Tags.Select(tag => $"{item.Name}: {tag.Key}={tag.Value}")),
        .. activity.Baggage.Select(static item => $"{item.Key}={item.Value}"),
    ]);

    public void Dispose() => _listener.Dispose();
}
