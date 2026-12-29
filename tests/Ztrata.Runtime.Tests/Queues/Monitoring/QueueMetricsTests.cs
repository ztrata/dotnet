using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

public sealed class QueueMetricsTests : QueueServerTest
{
    private const string Dispatched = "messaging.client.sent.messages";
    private const string Duration = "messaging.process.duration";
    private const string WaitTime = "ztrata.job.wait_time";
    private const string Running = "ztrata.queue.running_jobs";
    private const string Waiting = "ztrata.queue.waiting_jobs";
    private const string OldestWait = "ztrata.queue.oldest_job.wait_time";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Job_Is_Recorded_With_Nothing_But_Its_Type(bool stored)
    {
        var server = await StartAsync(stored);
        using var metrics = new MetricRecorder(server.App.Services);
        Assert.Equal(JobOutcome.Succeeded, await TrackAsync(server, new RenamedJob("private")));

        var dispatched = Assert.Single(metrics.Of(Dispatched, "renamed"));
        Assert.Equal(1, dispatched.Value);
        Assert.Equivalent(
            new Dictionary<string, object?>
            {
                ["messaging.system.name"] = "ztrata",
                ["messaging.operation.name"] = "dispatch",
                ["ztrata.job.name"] = "renamed",
            },
            dispatched.Tags,
            strict: true);
        Assert.Equivalent(
            new Dictionary<string, object?>
            {
                ["messaging.system.name"] = "ztrata",
                ["messaging.operation.name"] = "run",
                ["ztrata.job.name"] = "renamed",
                ["ztrata.job.result"] = "succeeded",
            },
            Assert.Single(metrics.Of(Duration, "renamed")).Tags,
            strict: true);
        Assert.Equal(["ztrata.job.name"], Assert.Single(metrics.Of(WaitTime, "renamed")).Tags.Keys);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Retries_Are_Told_Apart_From_Jobs_That_Failed_For_Good(bool stored)
    {
        var server = await StartAsync(stored);
        using var metrics = new MetricRecorder(server.App.Services);
        Assert.Equal(JobOutcome.Failed, await TrackAsync(server, new FailAlways()));

        var name = typeof(FailAlways).FullName!;
        Assert.Single(metrics.Of(Dispatched, name));
        var runs = metrics.Of(Duration, name);
        Assert.Equal(["retrying", "retrying", "failed"], runs.Select(static run => run.Tags["ztrata.job.result"]));
        Assert.All(runs, static run => Assert.Equal("System.InvalidOperationException", run.Tags["error.type"]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Waiting_And_Running_Jobs_Are_Measured(bool stored)
    {
        var server = await StartAsync(stored);
        using var metrics = new MetricRecorder(server.App.Services);
        Assert.Equal((0, 0, 0), (metrics.Read(Running), metrics.Read(Waiting), metrics.Read(OldestWait)));

        await new WaitForGate("busy").DispatchAsync(server.Queue, Token);
        Assert.Equal("busy started", await server.NextAsync(Token));
        var last = TrackAsync(server, new WriteEntry("a"));
        while (metrics.Read(Waiting) is not 1)
        {
            await Task.Delay(5, Token);
        }

        // One wait extends the reservation, and the other checks on tracked jobs if they are stored.
        await Clock.AdvanceAsync(TimeSpan.FromSeconds(10), waits: stored ? 2 : 1, Token);
        Assert.Equal((1, 1, 10), (metrics.Read(Running), metrics.Read(Waiting), metrics.Read(OldestWait)));

        server.Gates.Open("busy");
        await last;
        Assert.Equal(10, Assert.Single(metrics.Of(Duration, typeof(WaitForGate).FullName!)).Value);
        Assert.Equal(10, Assert.Single(metrics.Of(WaitTime, typeof(WriteEntry).FullName!)).Value);
        Assert.Equal((0, 0, 0), (metrics.Read(Running), metrics.Read(Waiting), metrics.Read(OldestWait)));
    }

    [Fact]
    public async Task Job_That_Could_Not_Be_Stored_Has_An_Error()
    {
        var server = await StartAsync(configureDriver: static driver => driver.Storing = static () => throw new IOException("private"));
        using var metrics = new MetricRecorder(server.App.Services);
        await Assert.ThrowsAsync<IOException>(() => new WriteEntry("a").DispatchAsync(server.Queue, Token));

        Assert.Equal("System.IO.IOException", Assert.Single(metrics.Of(Dispatched, typeof(WriteEntry).FullName!)).Tags["error.type"]);
    }

    [Fact]
    public async Task Job_Whose_Result_Could_Not_Be_Saved_Did_Not_Succeed()
    {
        var server = await StartAsync(configureDriver: static driver => driver.CompleteErrors = 1);
        using var metrics = new MetricRecorder(server.App.Services);
        await new WriteEntry("a").DispatchAsync(server.Queue, Token);

        MetricRecorder.Measured[] runs;
        while ((runs = metrics.Of(Duration, typeof(WriteEntry).FullName!)).Length == 0)
        {
            await Task.Delay(5, Token);
        }

        Assert.Equal("unsaved", Assert.Single(runs).Tags["ztrata.job.result"]);
    }

    [Fact]
    public async Task Slow_Driver_Does_Not_Hold_Up_Metrics()
    {
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var server = await StartAsync(configureDriver: driver => driver.ReadingBacklog = () => answer.Task);
        using var metrics = new MetricRecorder(server.App.Services);
        Assert.Null(metrics.Read(Waiting));

        // The answer is there for a later collection.
        answer.SetResult();
        while (metrics.Read(Waiting) is null)
        {
            await Task.Delay(5, Token);
        }

        Assert.Equal(0, metrics.Read(Waiting));
    }

    [Fact]
    public async Task Driver_With_An_Error_Reports_Nothing()
    {
        var isDown = false;
        var server = await StartAsync(configureDriver: driver =>
            driver.ReadingBacklog = () => isDown ? throw new IOException("The store is down.") : Task.CompletedTask);
        using var metrics = new MetricRecorder(server.App.Services);
        Assert.Equal(0, metrics.Read(Waiting));

        isDown = true;
        Assert.Null(metrics.Read(Waiting));
        Assert.Contains("The queue could not find out how many jobs are waiting.", server.Logs);
        Assert.Equal(0, metrics.Read(Running));
    }
}
