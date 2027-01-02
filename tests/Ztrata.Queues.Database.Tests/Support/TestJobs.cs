using System.Threading.Channels;
using Ztrata.DependencyInjection;

namespace Ztrata.Queues.Database.Tests;

/// <summary>What the jobs did, in order.</summary>
[Singleton]
public class JobLog
{
    private readonly Channel<string> _entries = Channel.CreateUnbounded<string>();

    public void Add(string entry) => _entries.Writer.TryWrite(entry);

    public Task<string> NextAsync(CancellationToken token) =>
        _entries.Reader.ReadAsync(token).AsTask().WaitAsync(TimeSpan.FromSeconds(20), token);
}

public record WriteEntry(string Text) : IShouldQueue
{
    public Task HandleAsync(JobLog log)
    {
        log.Add(Text);
        return Task.CompletedTask;
    }
}

[Retry(1, delay: 0)]
public record FailAlways(string Secret) : IShouldQueue
{
    public Task HandleAsync() => throw new InvalidOperationException($"Broken by {Secret}");

    public Task FailedAsync(JobLog log)
    {
        log.Add("failed");
        return Task.CompletedTask;
    }
}
