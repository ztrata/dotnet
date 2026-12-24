using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

public sealed class QueueTests : IAsyncLifetime
{
    private readonly LogCollector _logs = new();
    private readonly CancellationTokenSource _timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    private readonly WebApplication _app;
    private readonly IQueue _queue;
    private readonly JobLog _log;

    public QueueTests()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders().AddProvider(_logs);
        builder.AddZtrata();
        _app = builder.Build();
        _queue = _app.Services.GetRequiredService<IQueue>();
        _log = _app.Services.GetRequiredService<JobLog>();
    }

    private CancellationToken Token => _timeout.Token;

    public async ValueTask InitializeAsync()
    {
        _timeout.CancelAfter(TimeSpan.FromSeconds(30));
        await _app.StartAsync(Token);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        _timeout.Dispose();
    }

    [Fact]
    public async Task Jobs_Run_In_Order()
    {
        foreach (var text in new[] { "a", "b", "c" })
        {
            await new WriteEntry(text).DispatchAsync(_queue, Token);
        }

        Assert.Equal(["a", "b", "c"], [await _log.NextAsync(Token), await _log.NextAsync(Token), await _log.NextAsync(Token)]);
    }

    [Fact]
    public async Task Each_Job_Has_Its_Own_Scope()
    {
        for (var i = 0; i < 2; i++)
        {
            await new UseScope().DispatchAsync(_queue, Token);
            Assert.Equal("shared: True, reused: False", await _log.NextAsync(Token));
            Assert.Equal("scope disposed", await _log.NextAsync(Token));
        }
    }

    [Fact]
    public async Task Failed_Job_Is_Logged_And_The_Next_One_Runs()
    {
        await new Fail().DispatchAsync(_queue, Token);
        await new WriteEntry("next").DispatchAsync(_queue, Token);

        Assert.Equal("next", await _log.NextAsync(Token));
        var (level, message, exception) = Assert.Single(_logs.Entries);
        Assert.Equal(LogLevel.Error, level);
        Assert.Equal($"Job {typeof(Fail)} failed on attempt 1 and will not be retried.", message);
        Assert.Equal("Broken job", exception!.Message);
    }

    [Fact]
    public async Task Failed_Job_Is_Retried_With_A_Growing_Delay_And_A_New_Scope()
    {
        await new FailTwice().DispatchAsync(_queue, Token);

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            Assert.Equal($"attempt {attempt}, reused scope: False", await _log.NextAsync(Token));
            Assert.Equal("scope disposed", await _log.NextAsync(Token));
        }

        Assert.Equal(
            [
                (LogLevel.Warning, $"Job {typeof(FailTwice)} failed on attempt 1 and will be retried in 00:00:01."),
                (LogLevel.Warning, $"Job {typeof(FailTwice)} failed on attempt 2 and will be retried in 00:00:02."),
            ],
            _logs.Entries.Select(entry => (entry.Level, entry.Message)));
    }

    [Fact]
    public async Task Job_Is_Given_Up_After_Its_Last_Retry()
    {
        await new FailAlways().DispatchAsync(_queue, Token);
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            Assert.Equal("attempt", await _log.NextAsync(Token));
        }

        await _app.StopAsync(Token);

        // FailedAsync runs once, after the last attempt.
        Assert.Equal(["failed: Broken job"], _log.TakeAll());
        var last = _logs.Entries.Last();
        Assert.Equal((LogLevel.Error, $"Job {typeof(FailAlways)} failed on attempt 3 and will not be retried."), (last.Level, last.Message));
    }

    [Fact]
    public async Task FailedAsync_Has_Its_Own_Scope_And_May_Throw()
    {
        await new FailInFailedAsync().DispatchAsync(_queue, Token);
        await new WriteEntry("next").DispatchAsync(_queue, Token);

        Assert.Equal("scope disposed", await _log.NextAsync(Token));
        Assert.Equal("reused scope: False", await _log.NextAsync(Token));
        Assert.Equal("scope disposed", await _log.NextAsync(Token));
        Assert.Equal("next", await _log.NextAsync(Token));

        var last = _logs.Entries.Last();
        Assert.Equal((LogLevel.Error, $"FailedAsync of job {typeof(FailInFailedAsync)} threw an exception."), (last.Level, last.Message));
        Assert.Equal("Broken FailedAsync", last.Exception!.Message);
    }

    [Fact]
    public async Task Waiting_For_A_Retry_Does_Not_Hold_Up_Other_Jobs()
    {
        await new FailWithLongDelay().DispatchAsync(_queue, Token);
        await new WriteEntry("next").DispatchAsync(_queue, Token);

        Assert.Equal("attempt", await _log.NextAsync(Token));
        Assert.Equal("next", await _log.NextAsync(Token));
    }

    [Fact]
    public async Task Stopping_Gives_A_Waiting_Job_One_Last_Attempt()
    {
        await new FailWithLongDelay().DispatchAsync(_queue, Token);
        await new WriteEntry("next").DispatchAsync(_queue, Token);
        Assert.Equal("attempt", await _log.NextAsync(Token));
        Assert.Equal("next", await _log.NextAsync(Token));

        await _app.StopAsync(Token);

        Assert.Equal(["attempt"], _log.TakeAll());
        Assert.Equal($"Job {typeof(FailWithLongDelay)} failed on attempt 2 and will not be retried.", _logs.Entries.Last().Message);
    }

    [Fact]
    public async Task Stopping_Finishes_Queued_Jobs_And_Those_They_Dispatch()
    {
        var release = new TaskCompletionSource();
        await new DispatchWhenReleased(release.Task).DispatchAsync(_queue, Token);
        await new WriteEntry("queued").DispatchAsync(_queue, Token);
        Assert.Equal("waiting", await _log.NextAsync(Token));

        var stopping = _app.StopAsync(Token);
        Assert.False(stopping.IsCompleted);
        release.SetResult();
        await stopping;

        Assert.Equal(["queued", "chained"], _log.TakeAll());
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => new WriteEntry("late").DispatchAsync(_queue, Token));
        Assert.Contains("shut down", error.Message);
    }

    [Fact]
    public async Task Job_Is_Cancelled_When_Shutdown_Takes_Too_Long()
    {
        await new RunUntilCancelled().DispatchAsync(_queue, Token);
        await new WriteEntry("lost").DispatchAsync(_queue, Token);
        Assert.Equal("started", await _log.NextAsync(Token));

        // The host reports that it didn't stop in time.
        using var shutdown = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        await Record.ExceptionAsync(() => _app.StopAsync(shutdown.Token));

        Assert.Equal("cancelled", await _log.NextAsync(Token));
        Assert.Contains(_logs.Entries, entry => entry.Message == "The app shut down before 1 queued jobs could run.");
        Assert.Empty(_log.TakeAll());
    }

    [Fact]
    public async Task Worker_Can_Be_Stopped_After_It_Is_Disposed()
    {
        var worker = Assert.Single(
            _app.Services.GetServices<IHostedService>().OfType<BackgroundService>(),
            service => service.GetType().Namespace == "Ztrata.Queues");

        await new WriteEntry("started").DispatchAsync(_queue, Token);
        Assert.Equal("started", await _log.NextAsync(Token));

        worker.Dispose();
        await worker.StopAsync(Token);

        Assert.True(worker.ExecuteTask!.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task Dispatching_An_Unregistered_Job_Fails()
    {
        var services = new ServiceCollection();
        JobRegistration.AddJob<Fail>(services, (_, _, _) => Task.CompletedTask);
        await using var provider = services.BuildServiceProvider();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new WriteEntry("a").DispatchAsync(provider.GetRequiredService<IQueue>(), Token));

        Assert.Contains("is not a registered job", error.Message);
    }

    /// <summary>Keeps what the queue logs.</summary>
    private sealed class LogCollector : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) =>
            categoryName.StartsWith("Ztrata.Queues", StringComparison.Ordinal) ? this : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Enqueue((logLevel, formatter(state, exception), exception));

        public void Dispose()
        {
        }
    }
}
