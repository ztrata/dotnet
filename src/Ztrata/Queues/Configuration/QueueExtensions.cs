using Microsoft.Extensions.DependencyInjection;

namespace Ztrata.Queues;

public static class QueueExtensions
{
    /// <summary>Changes how background jobs run, or adds to the queue. The queue also works without this.</summary>
    public static QueueSetup UseQueue(this ZOptions options, Action<QueueOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.Services.AddOptions<QueueOptions>()
            .Configure(configure ?? (static _ => { }))
            .Validate(static queue => queue.Concurrency >= 1, "The queue's Concurrency must be at least 1.")
            .Validate(
                static queue => queue.Reservation > TimeSpan.Zero && queue.Reservation <= TimeSpan.FromDays(1),
                "The queue's Reservation must be more than zero, and at most one day.")
            .ValidateOnStart();
        return new(options);
    }
}
