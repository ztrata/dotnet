using Ztrata.Queues;

namespace Ztrata.Runtime.Tests;

/// <summary>What drivers that keep jobs outside the app's memory also have to do.</summary>
public abstract class StoredQueueDriverContract : QueueDriverContract
{
    /// <summary>Creates a driver for the same jobs, as another server would.</summary>
    protected abstract IQueueDriver CreateOther();

    [Fact]
    public async Task Job_And_Its_Attempt_Survive_A_Restart()
    {
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
        await Driver.RetryAsync(await ClaimAsync(), TimeSpan.Zero, Token);

        var job = (await CreateOther().ClaimAsync(Reservation, Token)).Job;

        Assert.Equal(("a", 2), (job.Id, job.Attempt));
    }

    [Fact]
    public async Task Job_Can_Be_Claimed_Again_When_Its_Reservation_Runs_Out()
    {
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
        var first = await Driver.ClaimAsync(TimeSpan.FromMilliseconds(100), Token);

        var second = await CreateOther().ClaimAsync(Reservation, Token);
        Assert.Equal(("a", 1), (second.Job.Id, second.Job.Attempt));

        // Whatever the first server does now must not affect the second.
        Assert.False(await Driver.ExtendAsync(first, Reservation, Token));
        Assert.False(await Driver.CompleteAsync(first, Token));
        Assert.False(await Driver.FailAsync(first, new InvalidOperationException("Broken"), Token));
        Assert.False(await Driver.RetryAsync(first, TimeSpan.Zero, Token));
        Assert.False(await Driver.ReleaseAsync(first, Token));
        await AssertNothingToClaimAsync();
        Assert.True(await Driver.IsPendingAsync("a", Token));
    }

    [Fact]
    public async Task Servers_Do_Not_Claim_The_Same_Job()
    {
        for (var i = 0; i < 50; i++)
        {
            await Driver.EnqueueAsync(CreateJob($"{i}"), TimeSpan.Zero, Token);
        }

        var claimed = await Task.WhenAll(new[] { Driver, CreateOther() }.Select(driver => Task.Run(async () =>
        {
            var ids = new List<string>();
            for (var i = 0; i < 25; i++)
            {
                ids.Add((await driver.ClaimAsync(Reservation, Token)).Job.Id);
            }

            return ids;
        })));

        Assert.Equal(50, claimed.SelectMany(static ids => ids).Distinct().Count());
    }
}
