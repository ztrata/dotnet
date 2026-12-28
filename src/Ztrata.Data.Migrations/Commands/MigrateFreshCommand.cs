using Microsoft.Extensions.DependencyInjection;
using Ztrata.Commands;

namespace Ztrata.Data.Migrations;

/// <summary>Drops the database for <c>ztrata migrate:fresh</c>, and then does the same as <c>ztrata migrate</c>.</summary>
internal sealed class MigrateFreshCommand(
    IServiceProvider services, MigrationContexts contexts, [FromKeyedServices("migrate")] IAppCommand migrate) : IAppCommand
{
    public async Task<int> RunAsync(AppCommandContext context, CancellationToken cancellationToken)
    {
        // Also checks the seeders, so that the data isn't lost if they can't run.
        Check(context);

        var arguments = MigrationArguments.Parse(context.Arguments, canSeed: true);
        try
        {
            await using var scope = services.CreateAsyncScope();
            Console.WriteLine(await DatabaseDropper.DropAsync(
                contexts.Choose(scope.ServiceProvider, arguments.Context), cancellationToken));
        }
        catch (MigrationException exception)
        {
            throw new AppCommandException(exception.Message);
        }

        return await migrate.RunAsync(context, cancellationToken);
    }

    public void Check(AppCommandContext context)
    {
        context.RequireForceInProduction("drop its database");
        migrate.Check(context);
    }
}
