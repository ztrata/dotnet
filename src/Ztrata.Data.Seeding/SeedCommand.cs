using Ztrata.Commands;

namespace Ztrata.Data.Seeding;

/// <summary>Seeds the database for <c>ztrata db:seed</c>. The arguments are the names of the seeders, or none for all of them.</summary>
internal sealed class SeedCommand(IServiceProvider services) : IAppCommand
{
    public string Name => "db:seed";

    public async Task<int> RunAsync(AppCommandContext context, CancellationToken cancellationToken)
    {
        context.RequireForceInProduction("seed its database");

        Seeder[] seeders;
        try
        {
            seeders = SeedingExtensions.Find(services, context.Arguments);
        }
        catch (InvalidOperationException exception)
        {
            throw new AppCommandException(exception.Message);
        }

        await SeedingExtensions.RunAsync(
            services, seeders, static seeder => Console.WriteLine($"Seeded {seeder.Type.Name}"), cancellationToken);
        return 0;
    }
}
