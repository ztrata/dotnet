namespace Ztrata.Queues;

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
