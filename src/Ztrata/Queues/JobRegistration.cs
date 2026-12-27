using System.ComponentModel;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Ztrata.Queues;

/// <summary>Used by the code Ztrata generates. Not meant to be called from your own code.</summary>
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

        services.AddOptions();
        services.AddLogging();
        services.TryAddSingleton<IQueueDriver, InMemoryDriver>();
        services.TryAddSingleton<JobCatalog>();
        services.TryAddSingleton<JobTracker>();
        services.TryAddSingleton<JobQueue>();
        services.TryAddSingleton<IQueue>(static provider => provider.GetRequiredService<JobQueue>());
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

/// <summary>Knows how to run one type of job.</summary>
/// <param name="Name">What the job is stored under.</param>
internal sealed record JobHandler(
    Type JobType,
    string Name,
    Func<IShouldQueue, IServiceProvider, CancellationToken, Task> HandleAsync,
    int Retries,
    int Delay,
    Func<IShouldQueue, Exception, IServiceProvider, CancellationToken, Task>? FailedAsync)
{
    /// <summary>How long to wait after an attempt has failed. Doubles each time, up to one day.</summary>
    public TimeSpan GetDelay(int attempt) =>
        TimeSpan.FromSeconds(Math.Min(Delay * Math.Pow(2, attempt - 1), TimeSpan.SecondsPerDay));
}
