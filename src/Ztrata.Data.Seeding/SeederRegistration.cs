using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ztrata.Commands;

namespace Ztrata.Data.Seeding;

/// <summary>Used by the code Ztrata generates. Not meant to be called from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class SeederRegistration
{
    /// <summary>Called even if there are no seeders, so that <c>ztrata db:seed</c> can say so.</summary>
    public static void AddSeeding(IServiceCollection services)
    {
        // Versions of the tool before 'ZTRATA_COMMAND' set this instead. The app would start and never finish.
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ZTRATA_SEED")))
        {
            throw new InvalidOperationException(
                "The 'ztrata' tool is too old for this app. Update it with 'dotnet tool update Ztrata.Cli --prerelease', and add '--global' if it is a global tool.");
        }

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IAppCommand, SeedCommand>());
    }

    public static void AddSeeder<TSeeder>(
        IServiceCollection services,
        Func<TSeeder, IServiceProvider, CancellationToken, Task> seed,
        int order = 0)
        where TSeeder : IDatabaseSeeder =>
        services.AddSingleton(new Seeder(
            typeof(TSeeder),
            order,
            (provider, token) => seed(ActivatorUtilities.CreateInstance<TSeeder>(provider), provider, token)));
}

/// <summary>Knows how to run one seeder.</summary>
internal sealed record Seeder(Type Type, int Order, Func<IServiceProvider, CancellationToken, Task> SeedAsync);
