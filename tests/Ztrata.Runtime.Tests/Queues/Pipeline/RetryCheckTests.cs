using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

/// <summary>Jobs that come with a package, which can check whether an error is worth a retry.</summary>
public sealed class RetryCheckTests
{
    [Fact]
    public async Task Job_Is_Retried_And_Settled_If_Its_Retry_Check_Throws()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        var token = timeout.Token;
        var store = new JobStore(TimeProvider.System);
        var attempts = 0;

        // Without AddZtrata(), which would add the job as one of the app's own.
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddSingleton<IQueueDriver>(new StoredDriver(store));
        JobRegistration.AddJob<Fail>(
            builder.Services,
            (_, _, _) =>
            {
                Interlocked.Increment(ref attempts);
                throw new InvalidOperationException("Broken job");
            },
            static _ => 1,
            delay: 0,
            static _ => throw new InvalidOperationException("Broken check"));
        using var host = builder.Build();
        await host.StartAsync(token);
        await host.Services.GetRequiredService<IQueue>().EnqueueAsync(new Fail(), token);

        while (true)
        {
            lock (store.Lock)
            {
                if (store.Failed.Count > 0)
                {
                    break;
                }
            }

            await Task.Delay(10, token);
        }

        await host.StopAsync(token);
        Assert.Equal(2, attempts);
        Assert.Equal((typeof(Fail).FullName!, "Broken job"), Assert.Single(store.Failed));
        Assert.Empty(store.Rows);
    }
}
