using System.ComponentModel;

namespace Ztrata.Queues;

/// <summary>Queues jobs and tells when they have finished. Meant for Ztrata's own packages.</summary>
[EditorBrowsable(EditorBrowsableState.Advanced)]
public interface ITrackedQueue
{
    /// <summary>Adds a job to the queue. Completes once the job is queued, not once it has run.</summary>
    /// <param name="finished">
    /// Called once, unless the job couldn't be queued. That can be before this method completes.
    /// It holds up the queue, so it should be quick. If it throws, the error is logged.
    /// </param>
    Task EnqueueAsync(IShouldQueue job, Action<JobOutcome> finished, CancellationToken cancellationToken = default);
}

/// <summary>How a job ended.</summary>
public enum JobOutcome
{
    Succeeded,

    /// <summary>The job failed and won't be retried. Its <c>FailedAsync</c> method has run.</summary>
    Failed,

    /// <summary>This app shut down first. A driver that stores jobs still has it, and it can run later.</summary>
    Interrupted,

    /// <summary>
    /// The job finished, but whether it succeeded isn't known. It ran on another server, or the driver had an error while saving the result.
    /// </summary>
    FinishedElsewhere,
}
