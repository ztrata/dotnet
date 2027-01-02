using Microsoft.Extensions.DependencyInjection;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

/// <summary>Jobs that are dispatched with a delay.</summary>
public sealed class DelayedJobTests : QueueServerTest
{
    private static readonly TimeSpan Delay = TimeSpan.FromMinutes(10);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Job_Runs_Once_Its_Delay_Has_Passed(bool stored)
    {
        var server = await StartAsync(stored);
        await new WriteEntry("delayed").DispatchAsync(server.Queue, delay: Delay, Token);

        await Clock.AdvanceAsync(Delay - TimeSpan.FromSeconds(1), waits: 1, Token);
        await new WriteEntry("next").DispatchAsync(server.Queue, Token);
        Assert.Equal("next", await server.NextAsync(Token));
        Assert.Empty(server.Log.TakeAll());

        await Clock.AdvanceAsync(TimeSpan.FromSeconds(2), waits: 1, Token);
        Assert.Equal("delayed", await server.NextAsync(Token));
    }

    [Fact]
    public async Task Delay_Can_Be_Longer_Than_A_Timer_Allows()
    {
        var server = await StartAsync(stored: false);
        await new WriteEntry("delayed").DispatchAsync(server.Queue, TimeSpan.FromDays(60), Token);

        await Clock.AdvanceAsync(TimeSpan.FromDays(61), waits: 1, Token);

        Assert.Equal("delayed", await server.NextAsync(Token));
        Assert.Empty(server.Logs);
    }

    [Fact]
    public async Task Retry_Delay_Starts_After_The_First_Attempt()
    {
        var server = await StartAsync();
        await new FailWithLongDelay().DispatchAsync(server.Queue, Delay, Token);
        Assert.Equal((1, Clock.GetUtcNow().UtcDateTime + Delay), GetRow());

        await Clock.AdvanceAsync(Delay, waits: 1, Token);
        Assert.Equal("attempt", await server.NextAsync(Token));
        while (GetRow().Attempt == 1)
        {
            await Task.Delay(5, Token);
        }

        Assert.Equal((2, Clock.GetUtcNow().UtcDateTime + TimeSpan.FromHours(1)), GetRow());

        (int Attempt, DateTime AvailableAt) GetRow()
        {
            lock (Store.Lock)
            {
                var row = Assert.Single(Store.Rows);
                return (row.Attempt, row.AvailableAt);
            }
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Negative_Delay_Is_An_Error(bool stored)
    {
        var server = await StartAsync(stored);

        var error = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => new WriteEntry("a").DispatchAsync(server.Queue, TimeSpan.FromTicks(-1), Token));

        Assert.Equal("delay", error.ParamName);
        Assert.Empty(Store.Rows);
    }

    [Fact]
    public async Task Job_Without_A_Delay_Runs_Straight_Away()
    {
        var server = await StartAsync(stored: false);

        // The first call could mean either overload, and has to keep compiling.
#pragma warning disable xUnit1051 // A token would choose the overload.
        await new WriteEntry("default").DispatchAsync(server.Queue, default);
#pragma warning restore xUnit1051
        await new WriteEntry("zero").DispatchAsync(server.Queue, TimeSpan.Zero, Token);

        Assert.Equal("default", await server.NextAsync(Token));
        Assert.Equal("zero", await server.NextAsync(Token));
    }

    [Fact]
    public async Task Stopping_Runs_Delayed_Jobs_In_Memory_That_Are_Due_And_Drops_The_Rest()
    {
        var server = await StartAsync(stored: false);
        await new WaitForGate("busy").DispatchAsync(server.Queue, Token);
        Assert.Equal("busy started", await server.NextAsync(Token));
        await new WriteEntry("due").DispatchAsync(server.Queue, Delay, Token);
        await new WriteEntry("later").DispatchAsync(server.Queue, Delay * 2, Token);
        await new WriteEntry("much later").DispatchAsync(server.Queue, Delay * 3, Token);
        Clock.Advance(Delay + TimeSpan.FromSeconds(1));

        var stopping = server.App.StopAsync(Token);
        server.Gates.Open("busy");
        await stopping;

        Assert.Equal(["busy finished", "due"], server.Log.TakeAll());
        Assert.Equal(["The app shut down before 2 delayed jobs were due, so they were dropped."], server.Logs);
    }

    [Fact]
    public async Task Delayed_Jobs_Dropped_On_Shutdown_Are_No_Longer_Pending()
    {
        var server = await StartAsync(stored: false);
        var driver = server.App.Services.GetRequiredService<IQueueDriver>();
        await driver.EnqueueAsync(new("a", "job", "{}", new Dictionary<string, string>()), Delay, Token);
        Assert.True(await driver.IsPendingAsync("a", Token));

        await server.App.StopAsync(Token);

        Assert.False(await driver.IsPendingAsync("a", Token));
        Clock.Advance(Delay * 2);
        Assert.Equal(0, (await driver.GetBacklogAsync(Token)).Waiting);
    }

    [Fact]
    public async Task Stopping_Leaves_Stored_Delayed_Jobs_In_The_Queue()
    {
        var first = await StartAsync();
        await new WriteEntry("delayed").DispatchAsync(first.Queue, Delay, Token);
        await first.App.StopAsync(Token);
        Assert.Empty(first.Log.TakeAll());
        Assert.Empty(first.Logs);

        var second = await StartAsync();
        await Clock.AdvanceAsync(Delay, waits: 1, Token);
        Assert.Equal("delayed", await second.NextAsync(Token));
    }
}
