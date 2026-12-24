using System.Threading.Channels;

namespace Ztrata.Queues;

/// <summary>Holds jobs in memory, so any that haven't run are lost if the process ends.</summary>
internal sealed class InMemoryQueue : IQueue
{
    private readonly Channel<QueuedJob> _channel = Channel.CreateUnbounded<QueuedJob>();
    private readonly Dictionary<Type, JobHandler> _handlers = [];

    public InMemoryQueue(IEnumerable<JobHandler> handlers)
    {
        foreach (var handler in handlers)
        {
            _handlers[handler.JobType] = handler;
        }
    }

    public ChannelReader<QueuedJob> Jobs => _channel.Reader;

    public Task EnqueueAsync(IShouldQueue job, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(job);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_handlers.TryGetValue(job.GetType(), out var handler))
        {
            throw new InvalidOperationException(
                $"'{job.GetType()}' is not a registered job. Jobs must be declared in the project that calls AddZtrata().");
        }

        return _channel.Writer.TryWrite(new(job, handler))
            ? Task.CompletedTask
            : throw new InvalidOperationException($"'{job.GetType()}' cannot be queued because the app has shut down its queue.");
    }

    /// <summary>Rejects any further jobs. Those already queued can still be read.</summary>
    public void Close() => _channel.Writer.TryComplete();
}

/// <param name="Attempt">Starts at 1, and goes up with each retry.</param>
internal readonly record struct QueuedJob(IShouldQueue Job, JobHandler Handler, int Attempt = 1);
