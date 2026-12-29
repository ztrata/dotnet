using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Ztrata.Health;

namespace Ztrata.Queues;

/// <summary>What <c>UseQueue()</c> returns. Adds to the queue, or goes on with the app's other options.</summary>
public sealed class QueueSetup : ZOptions
{
    internal QueueSetup(ZOptions options)
        : base(options)
    {
    }

    /// <summary>
    /// Adds a health check that reports a problem if jobs wait too long before they start, or if the queue's worker has stopped.
    /// Don't use it to restart servers, because that doesn't help a busy queue and can lose jobs.
    /// </summary>
    /// <param name="url">
    /// Where to respond with the result of only this check, such as <c>/health/queue</c>. Anyone can request it.
    /// If left out, the check has no URL of its own. Use a <c>[HealthChecks]</c> to restrict who can see it.
    /// </param>
    /// <param name="maxWait">How long the oldest job may have waited since it was due. Five minutes if left out.</param>
    /// <param name="name">What the health check is called.</param>
    /// <param name="failureStatus">What to report if there is a problem. Unhealthy if left out.</param>
    /// <param name="tags">Groups health checks for other code that chooses which ones to run.</param>
    public QueueSetup WithHealthChecks(
        string? url = null,
        TimeSpan? maxWait = null,
        string name = "queue",
        HealthStatus? failureStatus = null,
        IEnumerable<string>? tags = null)
    {
        var limit = maxWait ?? TimeSpan.FromMinutes(5);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(limit, TimeSpan.Zero, nameof(maxWait));

        if (url is not null)
        {
            HealthUrl.Add(Services, url, name);
        }

        Services.AddHealthChecks().Add(new(
            name,
            provider => new QueueHealthCheck(provider.GetService<QueueMonitor>(), provider.GetService<IQueueDriver>(), limit),
            failureStatus,
            tags));
        return this;
    }
}
