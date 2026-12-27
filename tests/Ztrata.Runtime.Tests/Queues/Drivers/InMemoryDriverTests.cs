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

    public void Dispose() => _services.Dispose();
}
