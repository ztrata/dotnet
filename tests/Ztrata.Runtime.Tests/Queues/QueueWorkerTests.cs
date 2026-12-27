using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

/// <summary>Several jobs at once, drivers that store jobs, and finding out when a job has finished.</summary>
public sealed class QueueWorkerTests : IAsyncLifetime
{
    private readonly CancellationTokenSource _timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    private readonly JobStore _store = new();
    private readonly List<Server> _servers = [];

    private CancellationToken Token => _timeout.Token;

    public ValueTask InitializeAsync()
    {
        _timeout.CancelAfter(TimeSpan.FromSeconds(30));
        return default;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var server in _servers)
        {
            await server.App.DisposeAsync();
        }

        _timeout.Dispose();
    }

    [Fact]
    public async Task Jobs_Run_At_Once_Up_To_The_Limit()
    {
        var server = await StartAsync(stored: false, static queue => queue.Concurrency = 2);
        foreach (var name in new[] { "a", "b", "c" })
        {
            await new WaitForGate(name).DispatchAsync(server.Queue, Token);
        }

        Assert.Equal(["a started", "b started"], new[] { await server.NextAsync(Token), await server.NextAsync(Token) }.Order());
        await Task.Delay(100, Token);
        Assert.Empty(server.Log.TakeAll());

        server.Gates.Open("b");
        Assert.Equal("b finished", await server.NextAsync(Token));
        Assert.Equal("c started", await server.NextAsync(Token));
    }

    [Fact]
    public async Task Stopping_Finishes_Jobs_That_Run_At_Once()
    {
        var server = await StartAsync(stored: false, static queue => queue.Concurrency = 2);
        foreach (var name in new[] { "a", "b", "c" })
        {
            await new WaitForGate(name).DispatchAsync(server.Queue, Token);
            server.Gates.Open(name);
        }

        await server.App.StopAsync(Token);

        Assert.Equal(3, server.Log.TakeAll().Count(static entry => entry.EndsWith("finished", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Concurrency_Must_Be_At_Least_One() =>
        await Assert.ThrowsAsync<OptionsValidationException>(() => StartAsync(stored: false, static queue => queue.Concurrency = 0));

    [Fact]
    public async Task Stored_Job_Is_Read_Back_And_Removed_Once_It_Has_Run()
    {
        var server = await StartAsync();
        await new WriteEntry("a").DispatchAsync(server.Queue, Token);

        Assert.Equal("a", await server.NextAsync(Token));
        await server.App.StopAsync(Token);
        Assert.Empty(_store.Rows);
        Assert.Empty(_store.Failed);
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
        Assert.Equal([(typeof(FailWithLongDelay).FullName!, 2), (typeof(WriteEntry).FullName!, 1)], _store.Rows.Select(row => (row.Name, row.Attempt)));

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
        static void Configure(QueueOptions queue) => queue.Reservation = TimeSpan.FromMilliseconds(600);
        var first = await StartAsync(configure: Configure);
        await new WaitForGate("a").DispatchAsync(first.Queue, Token);
        Assert.Equal("a started", await first.NextAsync(Token));

        var second = await StartAsync(configure: Configure);
        await Task.Delay(1500, Token);
        Assert.Empty(second.Log.TakeAll());

        first.Gates.Open("a");
        Assert.Equal("a finished", await first.NextAsync(Token));
    }

    [Fact]
    public async Task Job_Is_Cancelled_If_Its_Reservation_Is_Lost()
    {
        var server = await StartAsync(configure: static queue => queue.Reservation = TimeSpan.FromMilliseconds(300));
        await new RunUntilCancelled().DispatchAsync(server.Queue, Token);
        Assert.Equal("started", await server.NextAsync(Token));

        lock (_store.Lock)
        {
            _store.Rows[0].Token = "another server";
            _store.Rows[0].AvailableAt = DateTime.MaxValue;
        }

        Assert.Equal("cancelled", await server.NextAsync(Token));
        await server.App.StopAsync(Token);
        Assert.Equal("another server", Assert.Single(_store.Rows).Token);
        Assert.Contains(server.Logs, static message => message.Contains("The reservation of job"));
    }

    [Theory]
    [InlineData("Missing", "{}", "The queue has a job named Missing, which the app doesn't have. It was marked as failed.")]
    [InlineData("renamed", "not JSON", "Job Ztrata.Runtime.Tests.Jobs.RenamedJob could not be read from the queue. It was marked as failed.")]
    [InlineData("renamed", "{}", "Job Ztrata.Runtime.Tests.Jobs.RenamedJob could not be read from the queue. It was marked as failed.")]
    [InlineData("renamed", "null", "Job Ztrata.Runtime.Tests.Jobs.RenamedJob could not be read from the queue. It was marked as failed.")]
    public async Task Job_That_Cannot_Be_Read_Is_Kept_As_Failed_And_The_Next_One_Runs(string name, string data, string message)
    {
        _store.Rows.Add(new() { Id = "1", Name = name, Data = data, Details = [] });
        var server = await StartAsync();
        await new WriteEntry("next").DispatchAsync(server.Queue, Token);

        Assert.Equal("next", await server.NextAsync(Token));
        Assert.Equal(name, Assert.Single(_store.Failed).Name);
        Assert.Equal([message], server.Logs);
    }

    [Fact]
    public async Task Job_Is_Stored_Under_Its_Name()
    {
        var server = await StartAsync();
        await server.App.StopAsync(Token);
        await new RenamedJob("a").DispatchAsync(server.Queue, Token);

        var row = Assert.Single(_store.Rows);
        Assert.Equal(("renamed", """{"Text":"a"}"""), (row.Name, row.Data));
        Assert.Equal("a", await (await StartAsync()).NextAsync(Token));
    }

    [Fact]
    public async Task Jobs_Cannot_Share_A_Name()
    {
        var services = new ServiceCollection();
        JobRegistration.AddJob<RenamedJob>(services, static (_, _, _) => Task.CompletedTask);
        JobRegistration.AddJob<SameName>(services, static (_, _, _) => Task.CompletedTask);
        await using var provider = services.BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(provider.GetRequiredService<IQueue>);
        Assert.Contains("both jobs named 'renamed'", error.Message);
    }

    [Fact]
    public async Task Job_That_Cannot_Be_Stored_Fails_When_It_Is_Dispatched()
    {
        var stored = await StartAsync();
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => new HoldType(typeof(int)).DispatchAsync(stored.Queue, Token));
        Assert.Contains("can't be stored in the queue", error.Message);
        Assert.Empty(_store.Rows);

        // Jobs in memory aren't turned into JSON.
        var memory = await StartAsync(stored: false);
        Assert.Equal(JobOutcome.Succeeded, await TrackAsync(memory, new HoldType(typeof(int))));
    }

    [Fact]
    public async Task Job_That_Would_Lose_A_Value_Fails_When_It_Is_Dispatched()
    {
        var server = await StartAsync();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => HoldPrivateValue.Create(42).DispatchAsync(server.Queue, Token));

        Assert.Contains("'Value' is different after it is read back", error.Message);
        Assert.DoesNotContain("42", error.Message);
        Assert.Empty(_store.Rows);
    }

    [Fact]
    public async Task Stored_Job_Keeps_All_Its_Values()
    {
        var server = await StartAsync();
        var at = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(2));
        await new HoldValues(1, ["x", "y"]) { Name = "Ada", At = at, Prices = { ["a"] = 5m } }.DispatchAsync(server.Queue, Token);

        Assert.Equal($"1 x,y Ada {at:O} 5 2", await server.NextAsync(Token));
    }

    [Fact]
    public async Task Queue_Continues_After_The_Driver_Fails()
    {
        var server = await StartAsync(claimErrors: 1);
        await new WriteEntry("a").DispatchAsync(server.Queue, Token);

        Assert.Equal("a", await server.NextAsync(Token));
        Assert.Equal(["The queue could not look for jobs. It will try again in 00:00:01."], server.Logs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Details_Are_There_When_A_Job_Runs_Fails_And_Dispatches_Another(bool stored)
    {
        var server = await StartAsync(stored);
        CurrentTeam.Set("red");
        await new ShowTeam(true).DispatchAsync(server.Queue, Token);
        CurrentTeam.Set(null);
        await new ShowTeam(false).DispatchAsync(server.Queue, Token);

        var entries = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            entries.Add(await server.NextAsync(Token));
        }

        Assert.Equal(["handle: red", "failed: red", "handle: none", "failed: none", "handle: red", "failed: red"], entries);
    }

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

        lock (_store.Lock)
        {
            _store.Rows[0].Token = "another server";
            _store.Rows[0].AvailableAt = DateTime.MaxValue;
        }

        server.Gates.Open("a");
        Assert.EndsWith("finished", await server.NextAsync(Token));
        await Task.Delay(300, Token);
        Assert.False(tracked.IsCompleted);

        await server.App.StopAsync(Token);
        Assert.Equal(JobOutcome.Interrupted, await tracked);
        Assert.Single(_store.Rows);
    }

    [Fact]
    public async Task Error_In_The_Code_That_Is_Told_Does_Not_Fail_A_Dispatch_After_Shutdown()
    {
        var server = await StartAsync();
        await server.App.StopAsync(Token);

        await server.App.Services.GetRequiredService<ITrackedQueue>()
            .EnqueueAsync(new WriteEntry("a"), static _ => throw new InvalidOperationException("Broken callback"), Token);

        Assert.Single(_store.Rows);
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

    private async Task<JobOutcome> TrackAsync(Server server, IShouldQueue job)
    {
        var finished = new TaskCompletionSource<JobOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        await server.App.Services.GetRequiredService<ITrackedQueue>().EnqueueAsync(job, finished.SetResult, Token);
        return await finished.Task.WaitAsync(Token);
    }

    private async Task<Server> StartAsync(bool stored = true, Action<QueueOptions>? configure = null, int claimErrors = 0, int completeErrors = 0)
    {
        var logs = new QueueLogs();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders().AddProvider(logs);
        builder.Services.AddSingleton<IJobMiddleware, CurrentTeam>();
        if (stored)
        {
            builder.Services.AddSingleton<IQueueDriver>(new StoredDriver(_store) { ClaimErrors = claimErrors, CompleteErrors = completeErrors });
        }

        builder.AddZtrata(options => options.UseQueue(configure ?? (static _ => { })));
        var server = new Server(builder.Build(), logs.Messages);
        _servers.Add(server);
        await server.App.StartAsync(Token);
        return server;
    }

    /// <summary>Abstract, so that the generator doesn't register it for every test.</summary>
    [JobName("renamed")]
    private abstract record SameName : IShouldQueue;

    private sealed record Server(WebApplication App, ConcurrentQueue<string> Logs)
    {
        public IQueue Queue => App.Services.GetRequiredService<IQueue>();

        public JobLog Log => App.Services.GetRequiredService<JobLog>();

        public JobGates Gates => App.Services.GetRequiredService<JobGates>();

        public ValueTask<string> NextAsync(CancellationToken token) => Log.NextAsync(token);
    }

    private sealed class QueueLogs : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Messages { get; } = new();

        public ILogger CreateLogger(string categoryName) =>
            categoryName.StartsWith("Ztrata.Queues", StringComparison.Ordinal) ? this : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Messages.Enqueue(formatter(state, exception));

        public void Dispose()
        {
        }
    }
}
