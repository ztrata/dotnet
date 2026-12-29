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
        await driver.EnqueueAsync(CreateJob("a"), Token);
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
        await driver.EnqueueAsync(CreateJob("retry"), Token);
        await driver.RetryAsync(await driver.ClaimAsync(Reservation, Token), TimeSpan.FromMinutes(60), Token);
        clock.Advance(TimeSpan.FromMinutes(59));
        Assert.Equal(new() { Waiting = 0, OldestWait = TimeSpan.Zero }, await driver.GetBacklogAsync(Token));

        clock.Advance(TimeSpan.FromMinutes(2));
        await driver.EnqueueAsync(CreateJob("new"), Token);
        clock.Advance(TimeSpan.FromMinutes(3));
        Assert.Equal(new() { Waiting = 2, OldestWait = TimeSpan.FromMinutes(4) }, await driver.GetBacklogAsync(Token));

        // Counting the retry must not change that it comes first.
        var retry = await driver.ClaimAsync(Reservation, Token);
        Assert.Equal(("retry", TimeSpan.FromMinutes(4)), (retry.Job.Id, retry.Waited));
        Assert.Equal(new() { Waiting = 1, OldestWait = TimeSpan.FromMinutes(3) }, await driver.GetBacklogAsync(Token));
    }

    public void Dispose() => _services.Dispose();
}
