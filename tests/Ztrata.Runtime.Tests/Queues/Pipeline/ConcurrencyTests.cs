using Microsoft.Extensions.Options;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

/// <summary>Running several jobs at once.</summary>
public sealed class ConcurrencyTests : QueueServerTest
{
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
}
