using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ztrata.Commands;

namespace Ztrata.Data.Migrations;

/// <summary>Applies pending migrations for <c>ztrata migrate</c>, and then seeds the database if asked to.</summary>
internal sealed class MigrateCommand(
    IServiceProvider services, MigrationContexts contexts, IHostEnvironment environment) : IAppCommand
{
    public async Task<int> RunAsync(AppCommandContext context, CancellationToken cancellationToken)
    {
        // Also checks the seeders, so that the database isn't left migrated but empty.
        Check(context);

        var arguments = MigrationArguments.Parse(context.Arguments, canSeed: true);
        var count = 0;
        try
        {
            await using var scope = services.CreateAsyncScope();
            await DatabaseMigrator.MigrateAsync(
                contexts.Choose(scope.ServiceProvider, arguments.Context),
                migration =>
                {
                    count++;
                    Console.WriteLine($"Applied {migration}");
                },
                cancellationToken);
        }
        catch (MigrationException exception)
        {
            throw new AppCommandException(exception.Message);
        }

        if (count == 0)
        {
            Console.WriteLine("There is nothing to migrate.");
        }

        return arguments.Seed ? await FindSeeding().RunAsync(ForSeeding(context), cancellationToken) : 0;
    }

    public void Check(AppCommandContext context)
    {
        if (MigrationArguments.Parse(context.Arguments, canSeed: true).Seed)
        {
            FindSeeding().Check(ForSeeding(context));
        }
    }

    /// <summary>Leaves out the arguments, which <c>db:seed</c> would take for the names of seeders.</summary>
    private AppCommandContext ForSeeding(AppCommandContext context) => new(environment, [], context.IsForced);

    /// <summary>Uses the command of the seeding package, since not every app that migrates has that package.</summary>
    private IAppCommand FindSeeding() => services.GetKeyedService<IAppCommand>("db:seed")
        ?? throw new AppCommandException(
            "--seed needs Ztrata.Data.Seeding. Add it with 'dotnet add package Ztrata.Data.Seeding --prerelease'.");
}
