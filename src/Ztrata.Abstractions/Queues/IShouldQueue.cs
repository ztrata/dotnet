namespace Ztrata.Queues;

/// <summary>
/// Marks a job that runs in the background. The job needs a <c>HandleAsync</c> method that returns a task.
/// Its parameters are services, resolved when the job runs, and optionally a <see cref="CancellationToken"/>.
/// </summary>
public interface IShouldQueue;
