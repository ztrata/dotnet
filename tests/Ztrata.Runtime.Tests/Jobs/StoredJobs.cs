using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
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

/// <summary>The value can be written as JSON, but is zero when it is read back.</summary>
public record HoldPrivateValue : IShouldQueue
{
    public int Value { get; private set; }

    public static HoldPrivateValue Create(int value) => new() { Value = value };

    public Task HandleAsync() => Task.CompletedTask;
}

/// <summary>What an object or a base class holds is lost in JSON, unless something keeps its type.</summary>
public record HoldAny(object? Value = null, Shape? Shape = null, Shape[]? Shapes = null, Dictionary<string, object>? Values = null) : IShouldQueue
{
    public Task HandleAsync() => Task.CompletedTask;
}

public record Shape(string Color);

public record Circle(string Color) : Shape(Color)
{
    public int Radius { get; set; }
}

/// <summary>Keeps the types of its values, or declares them.</summary>
public record HoldKeptTypes(
    [property: JsonConverter(typeof(TextConverter))] object Text,
    Animal Animal,
    IReadOnlyList<Shape> Shapes,
    IReadOnlyDictionary<string, Shape> Named,
    JsonNode Json,
    (int, string)? Pair) : IShouldQueue
{
    public Task HandleAsync(JobLog log)
    {
        log.Add($"{Text.GetType().Name} {Animal.GetType().Name} {Shapes[0].Color} {Named["b"].Color} {Json["x"]} {Pair}");
        return Task.CompletedTask;
    }
}

[JsonDerivedType(typeof(Dog), "dog")]
public abstract record Animal;

public record Dog : Animal;

public sealed class TextConverter : JsonConverter<object>
{
    public override object? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetString();

    public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options) => writer.WriteStringValue((string)value);
}

/// <summary>Has values that are safe to store, in several of the ways a job can declare them.</summary>
public record HoldValues(int Id, string[] Tags) : IShouldQueue
{
    public required string Name { get; init; }

    public DateTimeOffset At { get; set; }

    public Dictionary<string, decimal> Prices { get; set; } = [];

    public int Count => Tags.Length;

    public Task HandleAsync(JobLog log)
    {
        log.Add($"{Id} {string.Join(',', Tags)} {Name} {At:O} {Prices["a"]} {Count}");
        return Task.CompletedTask;
    }
}

/// <summary>Finishes normally, even though it was cancelled.</summary>
public record IgnoreCancellation : IShouldQueue
{
    public async Task HandleAsync(JobLog log, CancellationToken cancellationToken)
    {
        log.Add("started");
        await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        log.Add("finished");
    }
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
