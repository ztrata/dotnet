using System.ComponentModel;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Ztrata.Queues;

/// <summary>Used by the code Ztrata generates, and by its packages. Not meant to be called from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class JobRegistration
{
    public static void AddJob<TJob>(
        IServiceCollection services,
        Func<TJob, IServiceProvider, CancellationToken, Task> handle,
        int retries = 0,
        int delay = 0,
        Func<TJob, Exception, IServiceProvider, CancellationToken, Task>? failed = null)
        where TJob : IShouldQueue
    {
        services.AddSingleton(new JobHandler(
            typeof(TJob),
            GetName(typeof(TJob)),
            (job, provider, token) => handle((TJob)job, provider, token),
            retries,
            delay,
            failed is null ? null : (job, exception, provider, token) => failed((TJob)job, exception, provider, token)));
        AddQueue(services);
    }

    /// <summary>Adds a job that comes with a package, whose retries depend on the app's options or on the error.</summary>
    /// <param name="retries">Called once the app runs, so that it can read options.</param>
    /// <param name="canRetry">Whether trying again could help after this error.</param>
    public static void AddJob<TJob>(
        IServiceCollection services,
        Func<TJob, IServiceProvider, CancellationToken, Task> handle,
        Func<IServiceProvider, int> retries,
        int delay,
        Func<Exception, bool> canRetry)
        where TJob : IShouldQueue
    {
        var name = GetName(typeof(TJob));
        services.AddSingleton(provider => new JobHandler(
            typeof(TJob),
            name,
            (job, scope, token) => handle((TJob)job, scope, token),
            retries(provider),
            delay,
            FailedAsync: null,
            canRetry));
        AddQueue(services);
    }

    private static void AddQueue(IServiceCollection services)
    {
        services.AddOptions();
        services.AddLogging();
        services.AddMetrics();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IQueueDriver, InMemoryDriver>();
        services.TryAddSingleton<JobCatalog>();
        services.TryAddSingleton<JobTracker>();
        services.TryAddSingleton<QueueMonitor>();
        services.TryAddSingleton<JobQueue>();
        services.TryAddSingleton<IQueue>(static provider => provider.GetRequiredService<JobQueue>());
        services.TryAddSingleton<IJobDispatcher>(static provider => provider.GetRequiredService<JobQueue>());
        services.TryAddSingleton<ITrackedQueue>(static provider => provider.GetRequiredService<JobQueue>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, QueueWorker>());
    }

    private static string GetName(Type type)
    {
        if (type.GetCustomAttribute<JobNameAttribute>(inherit: false) is not { } attribute)
        {
            return type.FullName!;
        }

        return !string.IsNullOrWhiteSpace(attribute.Name)
            ? attribute.Name
            : throw new InvalidOperationException($"The [JobName] of '{type}' is empty.");
    }
}
