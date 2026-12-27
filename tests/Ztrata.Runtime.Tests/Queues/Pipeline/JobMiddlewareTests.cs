using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

/// <summary>Details that packages store with jobs.</summary>
public sealed class JobMiddlewareTests : QueueServerTest
{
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
}
