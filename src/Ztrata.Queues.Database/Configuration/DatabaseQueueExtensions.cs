using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Ztrata.Queues;

public static class DatabaseQueueExtensions
{
    /// <summary>
    /// Keeps jobs in the app's database, and adds the tables for them to the context. Create those with a migration.
    /// </summary>
    /// <typeparam name="TContext">A context that the app registers with <c>UseData</c>.</typeparam>
    public static QueueSetup WithDatabase<TContext>(this QueueSetup queue, Action<DatabaseQueueOptions>? configure = null)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(queue);
        var services = queue.Services;
        if (services.Any(static service => service.ServiceType == typeof(JobSignal)))
        {
            // Jobs added to the other context would never run.
            throw new InvalidOperationException("The queue already has a database. Call WithDatabase() only once.");
        }

        services.AddOptions<DatabaseQueueOptions>()
            .Configure(configure ?? (static _ => { }))
            .Validate(
                static options => options.PollInterval > TimeSpan.Zero && options.PollInterval <= TimeSpan.FromDays(1),
                "The queue's PollInterval must be more than zero, and at most one day.")
            .Validate(
                static options => options.KeepFailedJobsFor is not { } time || (time > TimeSpan.Zero && time <= TimeSpan.FromDays(36500)),
                "The queue's KeepFailedJobsFor must be more than zero, and at most 100 years.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<JobSignal>();
        services.AddSingleton<IQueueDriver, DatabaseDriver<TContext>>();
        services.AddSingleton<IHostedService, FailedJobCleanup<TContext>>();
        services.ConfigureDbContext<TContext>(static (provider, options) =>
        {
            ((IDbContextOptionsBuilderInfrastructure)options).AddOrUpdateExtension(new JobTablesExtension());
            options.AddInterceptors(provider.GetRequiredService<JobSignal>());
        });
        return queue;
    }
}
