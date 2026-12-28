using Ztrata.Commands;

namespace Ztrata.Data.Seeding;

/// <summary>Seeds the database for <c>ztrata db:seed</c>. The arguments are the names of the seeders, or none for all of them.</summary>
internal sealed class SeedCommand(IServiceProvider services) : IAppCommand
{
    public async Task<int> RunAsync(AppCommandContext context, CancellationToken cancellationToken)
    {
        await SeedingExtensions.RunAsync(
            services, FindSeeders(context), static seeder => Console.WriteLine($"Seeded {seeder.Type.Name}"), cancellationToken);
        return 0;
    }

    public void Check(AppCommandContext context) => FindSeeders(context);

    private Seeder[] FindSeeders(AppCommandContext context)
    {
        context.RequireForceInProduction("seed its database");
        try
        {
            return SeedingExtensions.Find(services, context.Arguments);
        }
        catch (InvalidOperationException exception)
        {
            throw new AppCommandException(exception.Message);
        }
    }
}
