namespace Ztrata.Queues;

/// <summary>
/// Lets a package store details with every job and use them when it runs, without changing the jobs.
/// Register it as a singleton for this interface.
/// </summary>
public interface IJobMiddleware
{
    /// <summary>Called when a job is dispatched. Anything added to the details is stored with it.</summary>
    void OnDispatch(IShouldQueue job, IDictionary<string, string> details);

    /// <summary>
    /// Wraps each attempt at a job, and its <c>FailedAsync</c> method. Must call <paramref name="next"/>, which runs it.
    /// An exception counts as a failure of the job.
    /// </summary>
    Task InvokeAsync(JobContext context, Func<Task> next);
}

/// <summary>A job that is about to run.</summary>
/// <param name="Services">The service scope that the job runs in.</param>
public sealed record JobContext(JobMessage Job, IServiceProvider Services, CancellationToken CancellationToken);
