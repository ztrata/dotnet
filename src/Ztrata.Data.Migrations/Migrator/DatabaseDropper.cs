using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Ztrata.Data.Migrations;

/// <summary>Drops a whole database, so that it can be migrated from the start.</summary>
internal static class DatabaseDropper
{
    /// <returns>What happened, including the name of the database.</returns>
    public static async Task<string> DropAsync(DbContext db, CancellationToken cancellationToken)
    {
        // Migrating would fail because of this, but only once the data is gone.
        if (WouldRejectModels(db))
        {
            throw DatabaseMigrator.ModelsHaveChanged(db);
        }

        var database = Describe(db);
        try
        {
            return await db.Database.EnsureDeletedAsync(cancellationToken)
                ? $"Dropped database {database}"
                : $"Database {database} doesn't exist yet.";
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new MigrationException(
                $"Could not drop database {database}. {exception.GetBaseException().Message}\n"
                + "If the app's connection isn't allowed to drop databases, use one that is, "
                + "or undo every migration with 'ztrata migrate:rollback --step 9999' instead.",
                exception);
        }
    }

    /// <summary>Whether EF Core refuses to migrate, as it does by default if the models have changes without a migration.</summary>
    private static bool WouldRejectModels(DbContext db)
    {
        var warnings = db.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()?.WarningsConfiguration;
        return warnings?.GetBehavior(RelationalEventId.PendingModelChangesWarning) == WarningBehavior.Throw

            // Newer versions of EF Core accept differences from a snapshot that an older major version wrote.
            && db.GetService<IMigrationsAssembly>().ModelSnapshot?.Model.GetProductVersion() is { } version
            && version.Split('.')[0] == ProductInfo.GetVersion().Split('.')[0]
            && db.Database.HasPendingModelChanges();
    }

    private static string Describe(DbContext db)
    {
        var connection = db.Database.GetDbConnection();

        // SQLite calls every database 'main', and has no server. Its source is the file.
        return db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite"
            ? $"'{connection.DataSource}'"
            : $"'{connection.Database}' on '{connection.DataSource}'";
    }
}
