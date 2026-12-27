using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ztrata.Commands;

namespace Ztrata.Data.Migrations;

/// <summary>Lists applied and pending migrations for <c>ztrata migrate:status</c>, without changing anything.</summary>
internal sealed class MigrateStatusCommand(IServiceProvider services, MigrationContexts contexts) : IAppCommand
{
    public async Task<int> RunAsync(AppCommandContext context, CancellationToken cancellationToken)
    {
        var arguments = MigrationArguments.Parse(context.Arguments, canSeed: false);
        await using var scope = services.CreateAsyncScope();
        DbContext db;
        try
        {
            db = contexts.Choose(scope.ServiceProvider, arguments.Context);
        }
        catch (MigrationException exception)
        {
            throw new AppCommandException(exception.Message);
        }

        var known = db.Database.GetMigrations().ToArray();
        var applied = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToArray();
        foreach (var migration in known.Union(applied).Order(StringComparer.Ordinal))
        {
            var status = applied.Contains(migration) ? "Applied" : "Pending";
            Console.WriteLine($"{status}  {migration}{(known.Contains(migration) ? "" : " (not in this app)")}");
        }

        if (db.Database.HasPendingModelChanges())
        {
            Console.WriteLine(
                "Warning: The models have changes without a migration. Create one with 'dotnet ef migrations add <name>'.");
        }

        return 0;
    }

    public void Check(AppCommandContext context) => MigrationArguments.Parse(context.Arguments, canSeed: false);
}
