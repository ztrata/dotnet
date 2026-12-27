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
        var server = await StartAsync(configure: static queue => queue.Reservation = TimeSpan.FromMilliseconds(150));
        var tracked = TrackAsync(server, new FailWithLongDelay());
        Assert.Equal("attempt", await server.NextAsync(Token));

        await Task.Delay(300, Token);
        Assert.False(tracked.IsCompleted);

        await server.App.StopAsync(Token);
        Assert.Equal(JobOutcome.Interrupted, await tracked);
    }

    [Fact]
    public async Task Tracked_Job_That_Finished_On_Another_Server_Is_Reported()
    {
        static void Configure(QueueOptions queue) => queue.Reservation = TimeSpan.FromMilliseconds(600);
        var first = await StartAsync(configure: Configure);
        await new WaitForGate("busy").DispatchAsync(first.Queue, Token);
        Assert.Equal("busy started", await first.NextAsync(Token));
        var tracked = TrackAsync(first, new WriteEntry("a"));

        var second = await StartAsync(configure: Configure);

        Assert.Equal("a", await second.NextAsync(Token));
        Assert.Equal(JobOutcome.FinishedElsewhere, await tracked);
    }

    [Fact]
    public async Task Tracked_Job_Is_Not_Reported_Until_Its_Result_Is_Saved()
    {
        var server = await StartAsync(configure: static queue => queue.Reservation = TimeSpan.FromMilliseconds(600), completeErrors: 1);
        var tracked = TrackAsync(server, new WriteEntry("a"));
        Assert.Equal("a", await server.NextAsync(Token));

        // It is still in the queue, so it runs again once its reservation runs out.
        await Task.Delay(200, Token);
        Assert.False(tracked.IsCompleted);

        Assert.Equal("a", await server.NextAsync(Token));
        Assert.Equal(JobOutcome.Succeeded, await tracked);
        Assert.Contains(server.Logs, static message => message.Contains("could not save what happened"));
    }

    [Theory]
    [InlineData(300)] // Found out while the job runs
    [InlineData(60_000)] // Only found out when the job has finished
    public async Task Tracked_Job_Is_Not_Reported_If_Its_Reservation_Was_Lost(int reservation)
    {
        var server = await StartAsync(configure: queue => queue.Reservation = TimeSpan.FromMilliseconds(reservation));
        var tracked = TrackAsync(server, reservation == 300 ? new IgnoreCancellation() : new WaitForGate("a"));
        Assert.EndsWith("started", await server.NextAsync(Token));

        lock (Store.Lock)
        {
            Store.Rows[0].Token = "another server";
            Store.Rows[0].AvailableAt = DateTime.MaxValue;
        }

        server.Gates.Open("a");
        Assert.EndsWith("finished", await server.NextAsync(Token));
        await Task.Delay(300, Token);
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

    [Fact]
    public async Task Error_In_The_Code_That_Is_Told_Does_Not_Stop_The_Queue()
    {
        var server = await StartAsync(stored: false);
        var queue = server.App.Services.GetRequiredService<ITrackedQueue>();
        await queue.EnqueueAsync(new WriteEntry("a"), static _ => throw new InvalidOperationException("Broken callback"), Token);

        Assert.Equal(JobOutcome.Succeeded, await TrackAsync(server, new WriteEntry("b")));
        Assert.Equal(["Code that was told about a finished job threw an exception."], server.Logs);
    }
}
