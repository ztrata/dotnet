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

/// <summary>Also checks that the contract itself can be met.</summary>
public sealed class StoredDriverTests : StoredQueueDriverContract
{
    private readonly JobStore _store = new();

    public StoredDriverTests() => Driver = CreateOther();

    protected override IQueueDriver Driver { get; }

    protected override IQueueDriver CreateOther() => new StoredDriver(_store);
}
