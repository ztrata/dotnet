using System.Threading.Channels;
using Ztrata.DependencyInjection;
using Ztrata.Queues;

namespace Ztrata.Runtime.Tests.Jobs;

/// <summary>What the jobs did, in order.</summary>
[Singleton]
public class JobLog
{
    private readonly Channel<string> _entries = Channel.CreateUnbounded<string>();

    public void Add(string entry) => _entries.Writer.TryWrite(entry);

    public ValueTask<string> NextAsync(CancellationToken token) => _entries.Reader.ReadAsync(token);

    public string[] TakeAll()
    {
        var entries = new List<string>();
        while (_entries.Reader.TryRead(out var entry))
        {
            entries.Add(entry);
        }

        return [.. entries];
    }
}

[Scoped]
public sealed class JobScope(JobLog log) : IDisposable
{
    public bool IsUsed { get; set; }

    public void Dispose() => log.Add("scope disposed");
}

public record WriteEntry(string Text) : IShouldQueue
{
    public Task HandleAsync(JobLog log)
    {
        log.Add(Text);
        return Task.CompletedTask;
    }
}

public record UseScope : IShouldQueue
{
    public Task HandleAsync(JobScope first, JobScope second, JobLog log)
    {
        log.Add($"shared: {ReferenceEquals(first, second)}, reused: {first.IsUsed}");
        first.IsUsed = true;
        return Task.CompletedTask;
    }
}

public record Fail : IShouldQueue
{
    public Task HandleAsync() => throw new InvalidOperationException("Broken job");
}

[Retry(2, delaySeconds: 1)]
public record FailTwice : IShouldQueue
{
    private int _attempts;

    public Task HandleAsync(JobLog log, JobScope scope)
    {
        log.Add($"attempt {++_attempts}, reused scope: {scope.IsUsed}");
        scope.IsUsed = true;
        return _attempts <= 2 ? throw new InvalidOperationException("Broken job") : Task.CompletedTask;
    }
}

[Retry(2, delaySeconds: 0)]
public record FailAlways : IShouldQueue
{
    public Task HandleAsync(JobLog log)
    {
        log.Add("attempt");
        throw new InvalidOperationException("Broken job");
    }

    public Task FailedAsync(Exception exception, JobLog log)
    {
        log.Add($"failed: {exception.Message}");
        return Task.CompletedTask;
    }
}

/// <summary>Fails while handling its own failure.</summary>
public record FailInFailedAsync : IShouldQueue
{
    public Task HandleAsync(JobScope scope)
    {
        scope.IsUsed = true;
        throw new InvalidOperationException("Broken job");
    }

    public Task FailedAsync(JobScope scope, JobLog log)
    {
        log.Add($"reused scope: {scope.IsUsed}");
        throw new InvalidOperationException("Broken FailedAsync");
    }
}

/// <summary>The delay is longer than any test, so a retry only happens if something skips it.</summary>
[Retry(5, delaySeconds: 3600)]
public record FailWithLongDelay : IShouldQueue
{
    public Task HandleAsync(JobLog log)
    {
        log.Add("attempt");
        throw new InvalidOperationException("Broken job");
    }
}

/// <summary>Waits to be released, then dispatches another job.</summary>
public record DispatchWhenReleased(Task Released) : IShouldQueue
{
    public async Task HandleAsync(JobLog log, IQueue queue)
    {
        log.Add("waiting");
        await Released;
        await new WriteEntry("chained").DispatchAsync(queue);
    }
}

public record RunUntilCancelled : IShouldQueue
{
    public async Task HandleAsync(JobLog log, CancellationToken cancellationToken)
    {
        log.Add("started");
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        finally
        {
            log.Add("cancelled");
        }
    }
}
