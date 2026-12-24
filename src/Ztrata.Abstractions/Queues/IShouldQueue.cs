namespace Ztrata.Queues;

/// <summary>
/// Marks a job that runs in the background. The job needs a <c>HandleAsync</c> method that returns a task.
/// Its parameters are services, resolved when the job runs, and optionally a <see cref="CancellationToken"/>.
/// </summary>
/// <remarks>
/// A job can also have a <c>FailedAsync</c> method, which is called once the job has failed and won't be retried.
/// It works the same way, and can take the <see cref="Exception"/> as well.
/// </remarks>
public interface IShouldQueue;
