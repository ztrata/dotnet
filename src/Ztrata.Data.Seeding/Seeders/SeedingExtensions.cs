using Microsoft.Extensions.DependencyInjection;

namespace Ztrata.Data.Seeding;

public static class SeedingExtensions
{
    /// <summary>Runs the app's seeders, as <c>ztrata db:seed</c> does. Useful in tests.</summary>
    /// <param name="services">The app's services, such as <c>app.Services</c>.</param>
    /// <param name="cancellationToken">Stops the seeder that is running, and skips the rest.</param>
    public static Task SeedDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default) =>
        services.SeedDatabaseAsync([], cancellationToken);

    /// <summary>Runs only the seeders with these class names.</summary>
    /// <inheritdoc cref="SeedDatabaseAsync(IServiceProvider, CancellationToken)"/>
    public static Task SeedDatabaseAsync(
        this IServiceProvider services,
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(names);
        return RunAsync(services, Find(services, names), static _ => { }, cancellationToken);
    }

    /// <summary>Finds seeders in the order they should run. Leaving out the names finds all of them.</summary>
    internal static Seeder[] Find(IServiceProvider services, IReadOnlyCollection<string> names)
    {
        Seeder[] all = [.. services.GetServices<Seeder>()
            .OrderBy(static seeder => seeder.Order)
            .ThenBy(static seeder => seeder.Type.FullName, StringComparer.Ordinal)];
        if (all.Length == 0)
        {
            throw new InvalidOperationException("There are no seeders. Add a class that implements IDatabaseSeeder.");
        }

        if (names.FirstOrDefault(name => !all.Any(seeder => Matches(seeder, name))) is { } unknown)
        {
            throw new InvalidOperationException(
                $"There is no seeder called '{unknown}'. Choose from: {string.Join(", ", all.Select(static seeder => seeder.Type.Name))}.");
        }

        return names.Count == 0 ? all : [.. all.Where(seeder => names.Any(name => Matches(seeder, name)))];
    }

    internal static async Task RunAsync(
        IServiceProvider services,
        IEnumerable<Seeder> seeders,
        Action<Seeder> onSeeded,
        CancellationToken cancellationToken)
    {
        foreach (var seeder in seeders)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var scope = services.CreateAsyncScope();
            await seeder.SeedAsync(scope.ServiceProvider, cancellationToken);
            onSeeded(seeder);
        }
    }

    private static bool Matches(Seeder seeder, string name) => seeder.Type.Name == name || seeder.Type.FullName == name;
}
