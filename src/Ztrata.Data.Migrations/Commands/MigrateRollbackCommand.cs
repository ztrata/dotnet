using Microsoft.Extensions.DependencyInjection;
using Ztrata.Commands;

namespace Ztrata.Data.Migrations;

/// <summary>Undoes the latest migrations for <c>ztrata migrate:rollback</c>. Their files are kept.</summary>
internal sealed class MigrateRollbackCommand(IServiceProvider services, MigrationContexts contexts) : IAppCommand
{
    public async Task<int> RunAsync(AppCommandContext context, CancellationToken cancellationToken)
    {
        Check(context);

        var arguments = MigrationArguments.Parse(context.Arguments, canStep: true);
        var count = 0;
        try
        {
            await using var scope = services.CreateAsyncScope();
            var warning = await DatabaseRollback.UndoAsync(
                contexts.Choose(scope.ServiceProvider, arguments.Context),
                arguments.Step,
                migration =>
                {
                    count++;
                    Console.WriteLine($"Undid {migration}");
                },
                cancellationToken);
            if (warning is not null)
            {
                Console.WriteLine($"Warning: {warning}");
            }
        }
        catch (MigrationException exception)
        {
            throw new AppCommandException(exception.Message);
        }

        if (count == 0)
        {
            Console.WriteLine("There is nothing to undo.");
        }

        return 0;
    }

    public void Check(AppCommandContext context)
    {
        MigrationArguments.Parse(context.Arguments, canStep: true);
        context.RequireForceInProduction("undo migrations in its database");
    }
}
