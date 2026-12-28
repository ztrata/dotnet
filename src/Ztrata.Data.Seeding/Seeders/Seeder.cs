namespace Ztrata.Data.Seeding;

/// <summary>Knows how to run one seeder.</summary>
internal sealed record Seeder(Type Type, int Order, Func<IServiceProvider, CancellationToken, Task> SeedAsync);
