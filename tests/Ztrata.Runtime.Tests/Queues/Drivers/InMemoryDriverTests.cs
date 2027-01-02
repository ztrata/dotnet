using Microsoft.Extensions.DependencyInjection;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

public sealed class InMemoryDriverTests : QueueDriverContract, IDisposable
{
    private readonly ServiceProvider _services;

    public InMemoryDriverTests()
    {
        var services = new ServiceCollection();
        JobRegistration.AddJob<Fail>(services, static (_, _, _) => Task.CompletedTask);
        _services = services.BuildServiceProvider();
        Driver = _services.GetRequiredService<IQueueDriver>();
    }

    protected override IQueueDriver Driver { get; }

    [Fact]
    public async Task Retry_Is_Due_By_The_Clock_Of_The_App()
    {
        var clock = new QueueClock();
        var services = new ServiceCollection().AddSingleton<TimeProvider>(clock);
        JobRegistration.AddJob<Fail>(services, static (_, _, _) => Task.CompletedTask);
        await using var provider = services.BuildServiceProvider();
        var driver = provider.GetRequiredService<IQueueDriver>();
        await driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
        await driver.RetryAsync(await driver.ClaimAsync(Reservation, Token), TimeSpan.FromHours(1), Token);

        var claiming = driver.ClaimAsync(Reservation, Token);
        await clock.AdvanceAsync(TimeSpan.FromMinutes(59), waits: 1, Token);
        Assert.False(claiming.IsCompleted);

        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(2, (await claiming.WaitAsync(TimeSpan.FromSeconds(10), Token)).Job.Attempt);
    }

    [Fact]
    public async Task Retry_Only_Counts_As_Waiting_Once_It_Is_Due()
    {
        var clock = new QueueClock();
        var services = new ServiceCollection().AddSingleton<TimeProvider>(clock);
        JobRegistration.AddJob<Fail>(services, static (_, _, _) => Task.CompletedTask);
        await using var provider = services.BuildServiceProvider();
        var driver = provider.GetRequiredService<IQueueDriver>();
        await driver.EnqueueAsync(CreateJob("retry"), TimeSpan.Zero, Token);
        await driver.RetryAsync(await driver.ClaimAsync(Reservation, Token), TimeSpan.FromMinutes(60), Token);
        clock.Advance(TimeSpan.FromMinutes(59));
        Assert.Equal(new() { Waiting = 0, OldestWait = TimeSpan.Zero }, await driver.GetBacklogAsync(Token));

        clock.Advance(TimeSpan.FromMinutes(2));
        await driver.EnqueueAsync(CreateJob("new"), TimeSpan.Zero, Token);
        clock.Advance(TimeSpan.FromMinutes(3));
        Assert.Equal(new() { Waiting = 2, OldestWait = TimeSpan.FromMinutes(4) }, await driver.GetBacklogAsync(Token));

        // Counting the retry must not change that it comes first.
        var retry = await driver.ClaimAsync(Reservation, Token);
        Assert.Equal(("retry", TimeSpan.FromMinutes(4)), (retry.Job.Id, retry.Waited));
        Assert.Equal(new() { Waiting = 1, OldestWait = TimeSpan.FromMinutes(3) }, await driver.GetBacklogAsync(Token));
    }

    [Fact]
    public async Task Delayed_Jobs_Are_Counted_And_Claimed_By_When_They_Are_Due()
    {
        var clock = new QueueClock();
        var services = new ServiceCollection().AddSingleton<TimeProvider>(clock);
        JobRegistration.AddJob<Fail>(services, static (_, _, _) => Task.CompletedTask);
        await using var provider = services.BuildServiceProvider();
        var driver = provider.GetRequiredService<IQueueDriver>();
        await driver.EnqueueAsync(CreateJob("fourth"), TimeSpan.FromMinutes(30), Token);
        await driver.EnqueueAsync(CreateJob("second"), TimeSpan.FromMinutes(10), Token);
        await driver.EnqueueAsync(CreateJob("first"), TimeSpan.Zero, Token);
        clock.Advance(TimeSpan.FromMinutes(20));
        await driver.EnqueueAsync(CreateJob("third"), TimeSpan.Zero, Token);
        Assert.Equal(new() { Waiting = 3, OldestWait = TimeSpan.FromMinutes(20) }, await driver.GetBacklogAsync(Token));

        clock.Advance(TimeSpan.FromMinutes(20));
        foreach (var (id, waited) in new[] { ("first", 40), ("second", 30), ("third", 20), ("fourth", 10) })
        {
            Assert.Equal(TimeSpan.FromMinutes(waited), (await driver.GetBacklogAsync(Token)).OldestWait);
            var claim = await driver.ClaimAsync(Reservation, Token);
            Assert.Equal((id, TimeSpan.FromMinutes(waited)), (claim.Job.Id, claim.Waited));
        }
    }

    [Fact]
    public async Task Delayed_Job_Is_Not_Due_Until_All_Of_Its_Delay_Has_Passed()
    {
        var clock = new QueueClock();
        var services = new ServiceCollection().AddSingleton<TimeProvider>(clock);
        JobRegistration.AddJob<Fail>(services, static (_, _, _) => Task.CompletedTask);
        await using var provider = services.BuildServiceProvider();
        var driver = provider.GetRequiredService<IQueueDriver>();

        // Neither the time it is added nor its delay is a whole number of milliseconds.
        clock.Advance(TimeSpan.FromTicks(9_999));
        var delay = TimeSpan.FromTicks(15_000);
        await driver.EnqueueAsync(CreateJob("a"), delay, Token);
        clock.Advance(delay - TimeSpan.FromTicks(1));
        Assert.Equal(0, (await driver.GetBacklogAsync(Token)).Waiting);
        await AssertNothingToClaimAsync(driver);

        clock.Advance(TimeSpan.FromTicks(1));
        Assert.Equal(1, (await driver.GetBacklogAsync(Token)).Waiting);
        Assert.Equal(TimeSpan.Zero, (await driver.ClaimAsync(Reservation, Token)).Waited);
    }

    [Fact]
    public async Task Longest_Delay_Never_Ends()
    {
        var clock = new QueueClock();
        var services = new ServiceCollection().AddSingleton<TimeProvider>(clock);
        JobRegistration.AddJob<Fail>(services, static (_, _, _) => Task.CompletedTask);
        await using var provider = services.BuildServiceProvider();
        var driver = provider.GetRequiredService<IQueueDriver>();
        clock.Advance(TimeSpan.FromDays(1));

        await driver.EnqueueAsync(CreateJob("a"), TimeSpan.MaxValue, Token);

        Assert.Equal(0, (await driver.GetBacklogAsync(Token)).Waiting);
        await AssertNothingToClaimAsync(driver);
    }

    [Fact]
    public async Task Retries_Are_Counted_And_Claimed_By_When_They_Are_Due()
    {
        var clock = new QueueClock();
        var services = new ServiceCollection().AddSingleton<TimeProvider>(clock);
        JobRegistration.AddJob<Fail>(services, static (_, _, _) => Task.CompletedTask);
        await using var provider = services.BuildServiceProvider();
        var driver = provider.GetRequiredService<IQueueDriver>();

        var claims = new Queue<JobClaim>();
        for (var i = 0; i < 300; i++)
        {
            await driver.EnqueueAsync(CreateJob($"{i}"), TimeSpan.Zero, Token);
            claims.Enqueue(await driver.ClaimAsync(Reservation, Token));
        }

        // Compares the driver with a sorted list while retries come and go. Many are due at the same time.
        var random = new Random(1);
        var expected = new List<(string Id, int DueAt)>();
        var now = 0;
        for (var i = 0; i < 5000; i++)
        {
            if (random.Next(2) == 0 && claims.TryDequeue(out var held))
            {
                var delay = random.Next(200);
                Assert.True(await driver.RetryAsync(held, TimeSpan.FromSeconds(delay), Token));
                var index = expected.FindIndex(job => job.DueAt > now + delay);
                expected.Insert(index < 0 ? expected.Count : index, (held.Job.Id, now + delay));
            }
            else if (expected.Count > 0 && expected[0].DueAt <= now)
            {
                var claim = await driver.ClaimAsync(Reservation, Token);
                Assert.Equal((expected[0].Id, TimeSpan.FromSeconds(now - expected[0].DueAt)), (claim.Job.Id, claim.Waited));
                expected.RemoveAt(0);
                claims.Enqueue(claim);
            }

            if (random.Next(4) == 0)
            {
                var passed = random.Next(1, 5);
                clock.Advance(TimeSpan.FromSeconds(passed));
                now += passed;
            }

            var due = expected.Count(job => job.DueAt <= now);
            var oldest = TimeSpan.FromSeconds(due > 0 ? now - expected[0].DueAt : 0);
            Assert.Equal(new() { Waiting = due, OldestWait = oldest }, await driver.GetBacklogAsync(Token));
        }
    }

    public void Dispose() => _services.Dispose();
}
