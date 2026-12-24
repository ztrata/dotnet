using System.ComponentModel;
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
        int delaySeconds = 0,
        Func<TJob, Exception, IServiceProvider, CancellationToken, Task>? failed = null)
        where TJob : IShouldQueue
    {
        services.AddSingleton(new JobHandler(
            typeof(TJob),
            (job, provider, token) => handle((TJob)job, provider, token),
            retries,
            delaySeconds,
            failed is null ? null : (job, exception, provider, token) => failed((TJob)job, exception, provider, token)));

        services.TryAddSingleton<InMemoryQueue>();
        services.TryAddSingleton<IQueue>(static provider => provider.GetRequiredService<InMemoryQueue>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, QueueWorker>());
    }
}

/// <summary>Knows how to run one type of job.</summary>
internal sealed record JobHandler(
    Type JobType,
    Func<IShouldQueue, IServiceProvider, CancellationToken, Task> HandleAsync,
    int Retries,
    int DelaySeconds,
    Func<IShouldQueue, Exception, IServiceProvider, CancellationToken, Task>? FailedAsync)
{
    /// <summary>How long to wait after an attempt has failed. Doubles each time, up to one day.</summary>
    public TimeSpan GetDelay(int attempt) =>
        TimeSpan.FromSeconds(Math.Min(DelaySeconds * Math.Pow(2, attempt - 1), TimeSpan.SecondsPerDay));
}
