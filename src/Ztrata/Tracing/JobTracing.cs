using System.Diagnostics;
using Ztrata.Queues;

namespace Ztrata.Tracing;

/// <summary>
/// Reports jobs through .NET's tracing. The names follow OpenTelemetry's conventions for messaging where there are any.
/// A job's data is never included, and neither are the messages of exceptions, because those may contain it.
/// </summary>
internal static class JobTracing
{
    // The names that W3C Trace Context gives to these, so other tools can read them too.
    private const string TraceParent = "traceparent";
    private const string TraceState = "tracestate";

    private static readonly ActivitySource Source = new("Ztrata");

    public static Activity? StartDispatch(string id, string name) =>
        Source.HasListeners()
            ? Source.StartActivity($"dispatch {name}", ActivityKind.Producer, default(ActivityContext), CreateTags("dispatch", "send", id, name))
            : null;

    /// <summary>Stores what the job is dispatched by, so that its runs can link to it, even on another server.</summary>
    public static void Store(IDictionary<string, string> details)
    {
        // Even if nothing listens here, the server that runs the job may.
        if (Activity.Current is not { IdFormat: ActivityIdFormat.W3C, Id: { } id } current)
        {
            return;
        }

        details[TraceParent] = id;
        if (!string.IsNullOrEmpty(current.TraceStateString))
        {
            details[TraceState] = current.TraceStateString;
        }
    }

    /// <summary>
    /// Starts a trace of its own for each run, since a retry can come long after the request has ended.
    /// </summary>
    public static Activity? StartRun(JobMessage job)
    {
        if (!Source.HasListeners())
        {
            return null;
        }

        // The worker may have been started inside another activity, which has nothing to do with the job.
        Activity.Current = null;

        ActivityLink[]? links = ActivityContext.TryParse(
            job.Details.GetValueOrDefault(TraceParent), job.Details.GetValueOrDefault(TraceState), isRemote: true, out var dispatched)
            ? [new(dispatched)]
            : null;
        var tags = CreateTags("run", "process", job.Id, job.Name);
        tags.Add("ztrata.job.attempt", job.Attempt);
        return Source.StartActivity($"run {job.Name}", ActivityKind.Consumer, default(ActivityContext), tags, links);
    }

    public static void SetResult(Activity? activity, string result, Exception? exception)
    {
        activity?.SetTag("ztrata.job.result", result);
        if (exception is not null)
        {
            SetError(activity, exception);
        }
    }

    public static void SetError(Activity? activity, Exception exception) =>
        activity?.SetTag("error.type", exception.GetType().FullName).SetStatus(ActivityStatusCode.Error);

    private static ActivityTagsCollection CreateTags(string operation, string type, string id, string name) => new()
    {
        ["messaging.system.name"] = "ztrata",
        ["messaging.operation.name"] = operation,
        ["messaging.operation.type"] = type,
        ["messaging.message.id"] = id,
        ["ztrata.job.name"] = name,
    };
}
