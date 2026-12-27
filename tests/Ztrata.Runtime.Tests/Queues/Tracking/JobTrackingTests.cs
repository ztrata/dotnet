using Microsoft.Extensions.DependencyInjection;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

/// <summary>Finding out when a job has finished.</summary>
public sealed class JobTrackingTests : QueueServerTest
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Tracked_Job_Reports_How_It_Ended(bool stored)
    {
        var server = await StartAsync(stored);

        Assert.Equal(JobOutcome.Succeeded, await TrackAsync(server, new WriteEntry("a")));
        Assert.Equal("a", await server.NextAsync(Token));

        // By then, every retry and FailedAsync have run.
        Assert.Equal(JobOutcome.Failed, await TrackAsync(server, new FailAlways()));
        Assert.Equal(["attempt", "attempt", "attempt", "failed: Broken job"], server.Log.TakeAll());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Tracked_Jobs_Are_Reported_When_The_App_Shuts_Down(bool stored)
    {
        var server = await StartAsync(stored);
        var running = TrackAsync(server, new RunUntilCancelled());
        Assert.Equal("started", await server.NextAsync(Token));
        var waiting = TrackAsync(server, new WriteEntry("lost"));

        using var shutdown = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        await Record.ExceptionAsync(() => server.App.StopAsync(shutdown.Token));

        Assert.Equal(JobOutcome.Interrupted, await running);
        Assert.Equal(JobOutcome.Interrupted, await waiting);
    }

    [Fact]
    public async Task Job_Waiting_For_A_Retry_Is_Not_Finished()
    {
        var server = await StartAsync();
        var tracked = TrackAsync(server, new FailWithLongDelay());
        Assert.Equal("attempt", await server.NextAsync(Token));

        await PassChecksAsync(waits: 1);
        Assert.False(tracked.IsCompleted);

        await server.App.StopAsync(Token);
        Assert.Equal(JobOutcome.Interrupted, await tracked);
    }

    [Fact]
    public async Task Tracked_Job_That_Finished_On_Another_Server_Is_Reported()
    {
        var first = await StartAsync();
        await new WaitForGate("busy").DispatchAsync(first.Queue, Token);
        Assert.Equal("busy started", await first.NextAsync(Token));
        var tracked = TrackAsync(first, new WriteEntry("a"));

        var second = await StartAsync();

        Assert.Equal("a", await second.NextAsync(Token));
        while (!tracked.IsCompleted)
        {
            await Clock.AdvanceAsync(CheckInterval, waits: 3, Token);
            await Clock.WaitAsync(waits: 3, Token);
        }

        Assert.Equal(JobOutcome.FinishedElsewhere, await tracked);
    }

    [Fact]
    public async Task Tracked_Job_Is_Not_Reported_Until_Its_Result_Is_Saved()
    {
        var server = await StartAsync(configureDriver: static driver => driver.CompleteErrors = 1);
        var tracked = TrackAsync(server, new WriteEntry("a"));
        Assert.Equal("a", await server.NextAsync(Token));

        // It is still in the queue, so it runs again once its reservation runs out.
        await PassChecksAsync(waits: 1);
        Assert.False(tracked.IsCompleted);

        Clock.Advance(CheckInterval);

        Assert.Equal("a", await server.NextAsync(Token));
        Assert.Equal(JobOutcome.Succeeded, await tracked);
        Assert.Contains(server.Logs, static message => message.Contains("could not save what happened"));
    }

    [Theory]
    [InlineData(true)] // Found out while the job runs
    [InlineData(false)] // Only found out when the job has finished
    public async Task Tracked_Job_Is_Not_Reported_If_Its_Reservation_Was_Lost(bool whileRunning)
    {
        var server = await StartAsync();
        var tracked = TrackAsync(server, whileRunning ? new IgnoreCancellation() : new WaitForGate("a"));
        Assert.EndsWith("started", await server.NextAsync(Token));

        lock (Store.Lock)
        {
            Store.Rows[0].Token = "another server";
            Store.Rows[0].AvailableAt = DateTime.MaxValue;
        }

        if (whileRunning)
        {
            await Clock.AdvanceAsync(CheckInterval, waits: 2, Token);
        }

        server.Gates.Open("a");
        Assert.EndsWith("finished", await server.NextAsync(Token));
        await PassChecksAsync(waits: 1);
        Assert.False(tracked.IsCompleted);

        await server.App.StopAsync(Token);
        Assert.Equal(JobOutcome.Interrupted, await tracked);
        Assert.Single(Store.Rows);
    }

    [Fact]
    public async Task Error_In_The_Code_That_Is_Told_Does_Not_Fail_A_Dispatch_After_Shutdown()
    {
        var server = await StartAsync();
        await server.App.StopAsync(Token);

        await server.App.Services.GetRequiredService<ITrackedQueue>()
            .EnqueueAsync(new WriteEntry("a"), static _ => throw new InvalidOperationException("Broken callback"), Token);

        Assert.Single(Store.Rows);
        Assert.Equal(["Code that was told about a finished job threw an exception."], server.Logs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Job_That_Is_Being_Stored_During_Shutdown_Is_Only_Reported_Once_It_Is_Stored(bool stored)
    {
        var storing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var server = await StartAsync(configureDriver: driver => driver.Storing = () => storing.Task);
        var outcomes = new List<JobOutcome>();
        var enqueuing = server.App.Services.GetRequiredService<ITrackedQueue>().EnqueueAsync(new WriteEntry("a"), outcomes.Add, Token);

        await server.App.StopAsync(Token);
        Assert.Empty(outcomes);

        if (stored)
        {
            storing.SetResult();
            await enqueuing;
            Assert.Equal([JobOutcome.Interrupted], outcomes);
        }
        else
        {
            storing.SetException(new IOException("The store is down."));
            await Assert.ThrowsAsync<IOException>(() => enqueuing);
            Assert.Empty(outcomes);
        }
    }

    [Fact]
    public async Task Old_Claim_Does_Not_Affect_A_Newer_One_In_The_Same_App()
    {
        var claims = new List<JobClaim>();
        var oldClaim = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var newClaim = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var removed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        // The first claim is held back before it is saved, so its reservation runs out. The second is held back after the job is gone.
        async Task Hold(JobClaim claim, bool after)
        {
            bool isFirst;
            lock (claims)
            {
                if (!claims.Contains(claim))
                {
                    claims.Add(claim);
                }

                isFirst = claims[0] == claim;
            }

            if (isFirst && !after)
            {
                held.SetResult();
                await oldClaim.Task;
            }
            else if (!isFirst && after)
            {
                removed.SetResult();
                await newClaim.Task;
            }
        }

        var server = await StartAsync(
            configure: static queue => queue.Concurrency = 2,
            configureDriver: driver => driver.Completing = Hold);
        var tracked = TrackAsync(server, new WriteEntry("a"));
        await held.Task.WaitAsync(Token);
        Clock.Advance(Reservation);
        await removed.Task.WaitAsync(Token);

        oldClaim.SetResult();
        // The second wait is the time limit for saving the newer claim, which this also passes.
        await Clock.AdvanceAsync(CheckInterval, waits: 2, Token);
        await Clock.WaitAsync(waits: 1, Token);
        Assert.False(tracked.IsCompleted);

        newClaim.SetResult();
        Assert.Equal(JobOutcome.Succeeded, await tracked);
    }

    [Fact]
    public async Task Error_In_The_Code_That_Is_Told_Does_Not_Stop_The_Queue()
    {
        var server = await StartAsync(stored: false);
        var queue = server.App.Services.GetRequiredService<ITrackedQueue>();
        await queue.EnqueueAsync(new WriteEntry("a"), static _ => throw new InvalidOperationException("Broken callback"), Token);

        Assert.Equal(JobOutcome.Succeeded, await TrackAsync(server, new WriteEntry("b")));
        Assert.Equal(["Code that was told about a finished job threw an exception."], server.Logs);
    }

    /// <summary>Lets servers check on the jobs they track twice, which is less than a reservation.</summary>
    private async Task PassChecksAsync(int waits)
    {
        for (var i = 0; i < 2; i++)
        {
            await Clock.AdvanceAsync(CheckInterval, waits, Token);
        }

        await Clock.WaitAsync(waits, Token);
    }
}
