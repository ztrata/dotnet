namespace Ztrata.Queues;

/// <summary>
/// Runs a job again if it throws, with new services each time. Jobs in memory reuse the same job object.
/// Only use this on jobs that are safe to run more than once.
/// </summary>
/// <param name="times">How many times to retry after the first attempt.</param>
/// <param name="delay">How long to wait before the first retry. The wait doubles each time, up to one day.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public sealed class RetryAttribute(int times, int delay = 5) : Attribute
{
    public int Times { get; } = times;

    public int Delay { get; } = delay;
}
