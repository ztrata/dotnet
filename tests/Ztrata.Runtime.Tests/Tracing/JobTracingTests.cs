using System.Diagnostics;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests.Tracing;

public sealed class JobTracingTests : QueueServerTest
{
    private readonly TraceRecorder _traces = new();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        _traces.Dispose();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Run_Has_Its_Own_Trace_That_Links_To_The_Dispatch(bool stored)
    {
        var server = await StartAsync(stored);
        using var request = TraceRecorder.Start();
        request.TraceStateString = "vendor=1";
        Assert.Equal(JobOutcome.Succeeded, await TrackAsync(server, new RenamedJob("private")));

        var dispatch = Assert.Single(_traces.InTrace(request.TraceId, "dispatch"));
        Assert.Equal("dispatch renamed", dispatch.DisplayName);
        Assert.Equal(ActivityKind.Producer, dispatch.Kind);
        Assert.Equal(request.SpanId, dispatch.ParentSpanId);
        Assert.Equal("send", dispatch.GetTagItem("messaging.operation.type"));

        var run = Assert.Single(await _traces.RunsOfAsync(dispatch, 1, Token));
        Assert.Equal("run renamed", run.DisplayName);
        Assert.Equal(ActivityKind.Consumer, run.Kind);
        Assert.NotEqual(request.TraceId, run.TraceId);
        Assert.Equal(default, run.ParentSpanId);
        Assert.Equal("vendor=1", Assert.Single(run.Links).Context.TraceState);
        Assert.Equal("ztrata", run.GetTagItem("messaging.system.name"));
        Assert.Equal("run", run.GetTagItem("messaging.operation.name"));
        Assert.Equal("process", run.GetTagItem("messaging.operation.type"));
        Assert.Equal(dispatch.GetTagItem("messaging.message.id"), run.GetTagItem("messaging.message.id"));
        Assert.Equal("renamed", run.GetTagItem("ztrata.job.name"));
        Assert.Equal(1, run.GetTagItem("ztrata.job.attempt"));
        Assert.Equal("succeeded", run.GetTagItem("ztrata.job.result"));
        Assert.Equal(ActivityStatusCode.Unset, run.Status);
        Assert.DoesNotContain("private", TraceRecorder.Dump(dispatch) + TraceRecorder.Dump(run));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Retries_Link_To_The_Same_Dispatch(bool stored)
    {
        var server = await StartAsync(stored);
        using var request = TraceRecorder.Start();
        Assert.Equal(JobOutcome.Failed, await TrackAsync(server, new FailAlways()));

        var runs = await _traces.RunsOfAsync(Assert.Single(_traces.InTrace(request.TraceId, "dispatch")), 3, Token);
        Assert.Equal(
            [(1, "retrying"), (2, "retrying"), (3, "failed")],
            runs.Select(static run => ((int)run.GetTagItem("ztrata.job.attempt")!, (string)run.GetTagItem("ztrata.job.result")!)));
        Assert.Equal(3, runs.Select(static run => run.TraceId).Distinct().Count());
        Assert.All(runs, static run =>
        {
            Assert.Equal(ActivityStatusCode.Error, run.Status);
            Assert.Equal("System.InvalidOperationException", run.GetTagItem("error.type"));

            // The message of an exception can have personal data in it.
            Assert.DoesNotContain("Broken job", TraceRecorder.Dump(run));
        });
    }

    [Fact]
    public async Task Job_That_Is_Dispatched_By_A_Job_Links_To_Its_Run()
    {
        var server = await StartAsync();
        using var request = TraceRecorder.Start();
        await new ShowTeam(Again: true).DispatchAsync(server.Queue, Token);

        var first = Assert.Single(await _traces.RunsOfAsync(Assert.Single(_traces.InTrace(request.TraceId, "dispatch")), 1, Token));
        var dispatch = Assert.Single(_traces.InTrace(first.TraceId, "dispatch"));
        Assert.Equal(first.SpanId, dispatch.ParentSpanId);
        Assert.Single(await _traces.RunsOfAsync(dispatch, 1, Token));
    }

    [Fact]
    public async Task Interrupted_Job_Is_Not_An_Error()
    {
        var server = await StartAsync();
        using var request = TraceRecorder.Start();
        await new RunUntilCancelled().DispatchAsync(server.Queue, Token);
        Assert.Equal("started", await server.NextAsync(Token));

        using var shutdown = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        await Record.ExceptionAsync(() => server.App.StopAsync(shutdown.Token));

        var run = Assert.Single(await _traces.RunsOfAsync(Assert.Single(_traces.InTrace(request.TraceId, "dispatch")), 1, Token));
        Assert.Equal("interrupted", run.GetTagItem("ztrata.job.result"));
        Assert.Equal(ActivityStatusCode.Unset, run.Status);
    }

    [Fact]
    public async Task Job_That_Loses_Its_Reservation_As_It_Finishes_Is_Lost()
    {
        var server = await StartAsync(configureDriver: driver => driver.Completing = (_, removed) =>
        {
            if (!removed)
            {
                lock (Store.Lock)
                {
                    Store.Rows[0].Token = "another server";
                    Store.Rows[0].AvailableAt = DateTime.MaxValue;
                }
            }

            return Task.CompletedTask;
        });
        using var request = TraceRecorder.Start();
        await new WriteEntry("a").DispatchAsync(server.Queue, Token);

        var run = Assert.Single(await _traces.RunsOfAsync(Assert.Single(_traces.InTrace(request.TraceId, "dispatch")), 1, Token));
        Assert.Equal("lost", run.GetTagItem("ztrata.job.result"));
        Assert.Equal(ActivityStatusCode.Unset, run.Status);
    }

    [Fact]
    public async Task Job_Whose_Result_Could_Not_Be_Saved_Is_An_Error()
    {
        var server = await StartAsync(configureDriver: static driver => driver.CompleteErrors = 1);
        using var request = TraceRecorder.Start();
        await new WriteEntry("a").DispatchAsync(server.Queue, Token);

        var run = Assert.Single(await _traces.RunsOfAsync(Assert.Single(_traces.InTrace(request.TraceId, "dispatch")), 1, Token));
        Assert.Equal("unsaved", run.GetTagItem("ztrata.job.result"));
        Assert.Equal(ActivityStatusCode.Error, run.Status);
        Assert.Equal("System.IO.IOException", run.GetTagItem("error.type"));
        Assert.DoesNotContain("The store is down", TraceRecorder.Dump(run));
    }

    [Fact]
    public async Task Job_That_Could_Not_Be_Stored_Is_An_Error()
    {
        var server = await StartAsync(configureDriver: static driver => driver.Storing = static () => throw new IOException("private"));
        using var request = TraceRecorder.Start();
        await Assert.ThrowsAsync<IOException>(() => new WriteEntry("a").DispatchAsync(server.Queue, Token));

        var dispatch = Assert.Single(_traces.InTrace(request.TraceId, "dispatch"));
        Assert.Equal(ActivityStatusCode.Error, dispatch.Status);
        Assert.Equal("System.IO.IOException", dispatch.GetTagItem("error.type"));
        Assert.DoesNotContain("private", TraceRecorder.Dump(dispatch));
    }
}
