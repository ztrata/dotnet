using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

/// <summary>Starts apps that run jobs. Those that store jobs share them, as several servers would.</summary>
public abstract class QueueServerTest : IAsyncLifetime
{
    private readonly CancellationTokenSource _timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    private readonly List<Server> _servers = [];

    /// <summary>The default, which none of these tests change.</summary>
    protected static readonly TimeSpan Reservation = new QueueOptions().Reservation;

    /// <summary>How often servers extend reservations, and check on the jobs they track.</summary>
    protected static readonly TimeSpan CheckInterval = Reservation / 3;

    protected QueueServerTest() => Store = new(Clock);

    /// <summary>Shared by the servers and the store.</summary>
    protected QueueClock Clock { get; } = new();

    protected JobStore Store { get; }

    protected CancellationToken Token => _timeout.Token;

    public ValueTask InitializeAsync()
    {
        _timeout.CancelAfter(TimeSpan.FromSeconds(30));
        return default;
    }

    public virtual async ValueTask DisposeAsync()
    {
        foreach (var server in _servers)
        {
            await server.App.DisposeAsync();
        }

        _timeout.Dispose();
    }

    protected async Task<JobOutcome> TrackAsync(Server server, IShouldQueue job)
    {
        var finished = new TaskCompletionSource<JobOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        await server.App.Services.GetRequiredService<ITrackedQueue>().EnqueueAsync(job, finished.SetResult, Token);
        return await finished.Task.WaitAsync(Token);
    }

    protected async Task<Server> StartAsync(
        bool stored = true,
        Action<QueueOptions>? configure = null,
        Action<StoredDriver>? configureDriver = null,
        Action<ZOptions>? configureOptions = null)
    {
        var logs = new QueueLogs();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders().AddProvider(logs);
        builder.Services.AddSingleton<TimeProvider>(Clock);
        builder.Services.AddSingleton<IJobMiddleware, CurrentTeam>();
        if (stored)
        {
            var driver = new StoredDriver(Store);
            configureDriver?.Invoke(driver);
            builder.Services.AddSingleton<IQueueDriver>(driver);
        }

        builder.AddZtrata(options =>
        {
            options.UseQueue(configure ?? (static _ => { }));
            configureOptions?.Invoke(options);
        });
        var server = new Server(builder.Build(), logs.Messages);
        _servers.Add(server);
        await server.App.StartAsync(Token);
        return server;
    }

    protected sealed record Server(WebApplication App, ConcurrentQueue<string> Logs)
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
