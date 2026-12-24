namespace Ztrata.Queues;

/// <summary>
/// Runs a job again if it throws. The same job object is reused, with new services each time.
/// Only use this on jobs that are safe to run more than once.
/// </summary>
/// <param name="times">How many times to retry after the first attempt.</param>
/// <param name="delaySeconds">How long to wait before the first retry. The wait doubles each time, up to one day.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public sealed class RetryAttribute(int times, int delaySeconds = 5) : Attribute
{
    public int Times { get; } = times;

    public int DelaySeconds { get; } = delaySeconds;
}
