using Microsoft.Extensions.Time.Testing;

namespace Ztrata.Runtime.Tests;

/// <summary>Time that only passes when a test says so, however slow the computer is.</summary>
public sealed class QueueClock : FakeTimeProvider
{
    private int _waits;

    /// <summary>
    /// Moves the clock once the queue is waiting for it in this many places. If it moved while the queue was still busy,
    /// the queue would only start to wait afterwards, and miss it.
    /// </summary>
    /// <param name="waits">
    /// One for each server that stores jobs, which checks on the jobs it tracks, and one for each job that runs, whose reservation it extends.
    /// </param>
    public async Task AdvanceAsync(TimeSpan time, int waits, CancellationToken token)
    {
        await WaitAsync(waits, token);
        Advance(time);
    }

    public async Task WaitAsync(int waits, CancellationToken token)
    {
        while (Volatile.Read(ref _waits) != waits)
        {
            await Task.Delay(5, token);
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new Timer(this, base.CreateTimer(callback, state, dueTime, period));
        Interlocked.Increment(ref _waits);
        return timer;
    }

    private sealed class Timer(QueueClock clock, ITimer timer) : ITimer
    {
        private int _disposed;

        public bool Change(TimeSpan dueTime, TimeSpan period) => timer.Change(dueTime, period);

        public void Dispose()
        {
            timer.Dispose();
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                Interlocked.Decrement(ref clock._waits);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return default;
        }
    }
}
