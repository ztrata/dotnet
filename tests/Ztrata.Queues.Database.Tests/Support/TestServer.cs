using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ztrata.Queues.Database.Tests;

/// <summary>One of the servers that share a database. It only runs jobs once it is started.</summary>
public sealed class TestServer : IAsyncDisposable
{
    /// <summary>So long that a test would time out if it had to wait for it.</summary>
    public static readonly TimeSpan Never = TimeSpan.FromHours(10);

    public TestServer(
        TestDatabase database,
        Action<DatabaseQueueOptions>? configure = null,
        Action<QueueOptions>? configureQueue = null,
        bool retry = false,
        IInterceptor? interceptor = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.AddZtrata(options => options
            .UseData<ShopDb>(db =>
            {
                database.Configure(db, retry);
                if (interceptor is not null)
                {
                    db.AddInterceptors(interceptor);
                }
            })
            .UseQueue(configureQueue)
            .WithDatabase<ShopDb>(queue =>
            {
                queue.PollInterval = Never;
                configure?.Invoke(queue);
            }));
        App = builder.Build();
    }

    public WebApplication App { get; }

    public IQueueDriver Driver => App.Services.GetRequiredService<IQueueDriver>();

    public IQueue Queue => App.Services.GetRequiredService<IQueue>();

    public JobLog Log => App.Services.GetRequiredService<JobLog>();

    public async Task<T> UseDbAsync<T>(Func<ShopDb, Task<T>> use)
    {
        await using var scope = App.Services.CreateAsyncScope();
        return await use(scope.ServiceProvider.GetRequiredService<ShopDb>());
    }

    public Task<FailedJob[]> GetFailedAsync() => UseDbAsync(static db => db.Set<FailedJob>().ToArrayAsync());

    public async ValueTask DisposeAsync()
    {
        // Disposing alone does not wait for the worker, which could then still have the database open when a test deletes it.
        if (App.Lifetime.ApplicationStarted.IsCancellationRequested)
        {
            await App.StopAsync();
        }

        await App.DisposeAsync();
    }
}
