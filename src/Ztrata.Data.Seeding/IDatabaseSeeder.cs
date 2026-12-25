namespace Ztrata.Data.Seeding;

/// <summary>
/// Marks a class that fills the database when <c>ztrata db:seed</c> is run.
/// Add a <c>SeedAsync</c> method that takes the services it needs, such as your <c>DbContext</c>, and optionally a
/// <see cref="CancellationToken"/>. Each seeder runs in its own service scope.
/// </summary>
public interface IDatabaseSeeder;
