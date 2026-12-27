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

    public void Dispose() => _services.Dispose();
}
