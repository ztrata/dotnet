namespace Ztrata.Queues;

/// <summary>Knows how to run one type of job.</summary>
/// <param name="Name">What the job is stored under.</param>
/// <param name="CanRetry">Whether trying again could help after this error. It always could if left out.</param>
internal sealed record JobHandler(
    Type JobType,
    string Name,
    Func<IShouldQueue, IServiceProvider, CancellationToken, Task> HandleAsync,
    int Retries,
    int Delay,
    Func<IShouldQueue, Exception, IServiceProvider, CancellationToken, Task>? FailedAsync,
    Func<Exception, bool>? CanRetry = null)
{
    /// <summary>How long to wait after an attempt has failed. Doubles each time, up to one day.</summary>
    public TimeSpan GetDelay(int attempt) =>
        TimeSpan.FromSeconds(Math.Min(Delay * Math.Pow(2, attempt - 1), TimeSpan.SecondsPerDay));
}
