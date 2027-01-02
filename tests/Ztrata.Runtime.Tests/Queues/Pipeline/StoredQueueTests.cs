using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

/// <summary>Running jobs from a driver that stores them.</summary>
public sealed class StoredQueueTests : QueueServerTest
{
    [Fact]
    public async Task Stored_Job_Is_Read_Back_And_Removed_Once_It_Has_Run()
    {
        var server = await StartAsync();
        await new WriteEntry("a").DispatchAsync(server.Queue, Token);

        Assert.Equal("a", await server.NextAsync(Token));
        await server.App.StopAsync(Token);
        Assert.Empty(Store.Rows);
        Assert.Empty(Store.Failed);
    }

    [Fact]
    public async Task Server_That_Runs_No_Jobs_Still_Finds_Out_When_They_Finish()
    {
        var web = await StartAsync(configure: static queue => queue.RunJobs = false);
        var tracking = TrackAsync(web, new WriteEntry("a"));
        var worker = await StartAsync();

        Assert.Equal("a", await worker.NextAsync(Token));
        while (!tracking.IsCompleted)
        {
            Clock.Advance(CheckInterval);
            await Task.Delay(10, Token);
        }

        Assert.Equal(JobOutcome.FinishedElsewhere, await tracking);
        Assert.Empty(web.Log.TakeAll());
    }

    [Fact]
    public async Task Jobs_In_Memory_Have_To_Run_On_The_Same_Server()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            StartAsync(stored: false, configure: static queue => queue.RunJobs = false));

        Assert.Contains("RunJobs", exception.Message);
    }

    [Fact]
    public async Task Stopping_Leaves_Stored_Jobs_And_Retries_In_The_Queue()
    {
        var first = await StartAsync();
        await new FailWithLongDelay().DispatchAsync(first.Queue, Token);
        Assert.Equal("attempt", await first.NextAsync(Token));
        await new WaitForGate("a").DispatchAsync(first.Queue, Token);
        await new WriteEntry("b").DispatchAsync(first.Queue, Token);
        Assert.Equal("a started", await first.NextAsync(Token));

        var stopping = first.App.StopAsync(Token);
        first.Gates.Open("a");
        await stopping;

        Assert.Equal(["a finished"], first.Log.TakeAll());
        Assert.Equal([(typeof(FailWithLongDelay).FullName!, 2), (typeof(WriteEntry).FullName!, 1)], Store.Rows.Select(row => (row.Name, row.Attempt)));

        var second = await StartAsync();
        Assert.Equal("b", await second.NextAsync(Token));
    }

    [Fact]
    public async Task Interrupted_Job_Is_Released_For_Another_Server()
    {
        var first = await StartAsync();
        await new WaitForGate("a").DispatchAsync(first.Queue, Token);
        Assert.Equal("a started", await first.NextAsync(Token));

        using var shutdown = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        await Record.ExceptionAsync(() => first.App.StopAsync(shutdown.Token));

        // Its reservation is a minute, so this would time out if the job were still reserved.
        var second = await StartAsync();
        Assert.Equal("a started", await second.NextAsync(Token));
    }

    [Fact]
    public async Task Reservation_Is_Extended_While_A_Job_Runs()
    {
        var first = await StartAsync();
        await new WaitForGate("a").DispatchAsync(first.Queue, Token);
        Assert.Equal("a started", await first.NextAsync(Token));

        var second = await StartAsync();
        for (var i = 0; i < 6; i++)
        {
            await Clock.AdvanceAsync(CheckInterval, waits: 3, Token);
        }

        await Clock.WaitAsync(waits: 3, Token);
        Assert.Equal(Store.Now + Reservation, Store.Rows[0].AvailableAt);
        Assert.Empty(second.Log.TakeAll());

        first.Gates.Open("a");
        Assert.Equal("a finished", await first.NextAsync(Token));
    }

    [Fact]
    public async Task Job_Is_Cancelled_If_Its_Reservation_Is_Lost()
    {
        var server = await StartAsync();
        await new RunUntilCancelled().DispatchAsync(server.Queue, Token);
        Assert.Equal("started", await server.NextAsync(Token));

        lock (Store.Lock)
        {
            Store.Rows[0].Token = "another server";
            Store.Rows[0].AvailableAt = DateTime.MaxValue;
        }

        await Clock.AdvanceAsync(CheckInterval, waits: 2, Token);
        Assert.Equal("cancelled", await server.NextAsync(Token));
        await server.App.StopAsync(Token);
        Assert.Equal("another server", Assert.Single(Store.Rows).Token);
        Assert.Contains(server.Logs, static message => message.Contains("The reservation of job"));
    }

    [Fact]
    public async Task Queue_Continues_After_The_Driver_Fails()
    {
        var server = await StartAsync(configureDriver: static driver => driver.ClaimErrors = 1);
        await new WriteEntry("a").DispatchAsync(server.Queue, Token);
        await Clock.AdvanceAsync(TimeSpan.FromSeconds(1), waits: 2, Token);

        Assert.Equal("a", await server.NextAsync(Token));
        Assert.Equal(["The queue could not look for jobs. It will try again in 00:00:01."], server.Logs);
    }
}
