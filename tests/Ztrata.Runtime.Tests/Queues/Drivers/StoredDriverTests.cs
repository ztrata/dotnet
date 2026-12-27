using Ztrata.Queues;

namespace Ztrata.Runtime.Tests;

/// <summary>Also checks that the contract itself can be met.</summary>
public sealed class StoredDriverTests : StoredQueueDriverContract
{
    private readonly JobStore _store = new(TimeProvider.System);

    public StoredDriverTests() => Driver = CreateOther();

    protected override IQueueDriver Driver { get; }

    protected override IQueueDriver CreateOther() => new StoredDriver(_store);
}
