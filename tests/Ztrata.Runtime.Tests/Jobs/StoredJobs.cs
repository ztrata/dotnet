using System.Collections.Concurrent;
using Ztrata.DependencyInjection;
using Ztrata.Queues;

namespace Ztrata.Runtime.Tests.Jobs;

/// <summary>Holds jobs back until a test lets them continue.</summary>
[Singleton]
public class JobGates
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource> _gates = new();

    public Task WaitAsync(string name, CancellationToken token) => Get(name).Task.WaitAsync(token);

    public void Open(string name) => Get(name).TrySetResult();

    private TaskCompletionSource Get(string name) =>
        _gates.GetOrAdd(name, static _ => new(TaskCreationOptions.RunContinuationsAsynchronously));
}

public record WaitForGate(string Name) : IShouldQueue
{
    public async Task HandleAsync(JobLog log, JobGates gates, CancellationToken cancellationToken)
    {
        log.Add($"{Name} started");
        await gates.WaitAsync(Name, cancellationToken);
        log.Add($"{Name} finished");
    }
}

[JobName("renamed")]
public record RenamedJob(string Text) : IShouldQueue
{
    public Task HandleAsync(JobLog log)
    {
        log.Add(Text);
        return Task.CompletedTask;
    }
}

/// <summary>A type can't be written as JSON.</summary>
public record HoldType(Type Type) : IShouldQueue
{
    public Task HandleAsync() => Task.CompletedTask;
}

/// <summary>Reports the team it was dispatched by, and dispatches another job that does the same.</summary>
public record ShowTeam(bool Again) : IShouldQueue
{
    public async Task HandleAsync(JobLog log, IQueue queue)
    {
        log.Add($"handle: {CurrentTeam.Name}");
        if (Again)
        {
            await new ShowTeam(false).DispatchAsync(queue);
        }

        throw new InvalidOperationException("Broken job");
    }

    public Task FailedAsync(JobLog log)
    {
        log.Add($"failed: {CurrentTeam.Name}");
        return Task.CompletedTask;
    }
}

/// <summary>Carries the current team over to jobs, as a package could.</summary>
public sealed class CurrentTeam : IJobMiddleware
{
    private static readonly AsyncLocal<string?> Current = new();

    public static string Name => Current.Value ?? "none";

    public static void Set(string? name) => Current.Value = name;

    public void OnDispatch(IShouldQueue job, IDictionary<string, string> details)
    {
        if (Current.Value is { } name)
        {
            details["team"] = name;
        }
    }

    public async Task InvokeAsync(JobContext context, Func<Task> next)
    {
        Current.Value = context.Job.Details.GetValueOrDefault("team");
        await next();
    }
}
