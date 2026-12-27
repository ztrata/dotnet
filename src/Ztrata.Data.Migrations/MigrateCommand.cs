using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ztrata.Commands;

namespace Ztrata.Data.Migrations;

/// <summary>Applies pending migrations for <c>ztrata migrate</c>, and then seeds the database if asked to.</summary>
internal sealed class MigrateCommand(IServiceProvider services, IHostEnvironment environment) : IAppCommand
{
    public async Task<int> RunAsync(AppCommandContext context, CancellationToken cancellationToken)
    {
        var arguments = MigrationArguments.Parse(context.Arguments, canSeed: true);

        // Checked first, so that the database isn't left migrated but empty.
        var seeding = arguments.Seed ? FindSeeding(context) : null;
        var count = 0;
        try
        {
            await using var scope = services.CreateAsyncScope();
            await DatabaseMigrator.MigrateAsync(
                MigrationContexts.Choose(scope.ServiceProvider, arguments.Context),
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

        return seeding is null ? 0 : await seeding.RunAsync(new(environment, [], context.IsForced), cancellationToken);
    }

    /// <summary>Uses the command of the seeding package, since not every app that migrates has that package.</summary>
    private IAppCommand FindSeeding(AppCommandContext context)
    {
        var command = services.GetKeyedService<IAppCommand>("db:seed")
            ?? throw new AppCommandException(
                "--seed needs Ztrata.Data.Seeding. Add it with 'dotnet add package Ztrata.Data.Seeding --prerelease'.");
        context.RequireForceInProduction("seed its database");
        return command;
    }
}
