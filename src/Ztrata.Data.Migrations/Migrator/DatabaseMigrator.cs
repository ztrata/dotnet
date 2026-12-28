using System.Data.Common;
using System.Diagnostics;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ztrata.Data.Migrations;

/// <summary>Applies pending migrations, and explains what went wrong if one fails.</summary>
internal static class DatabaseMigrator
{
    /// <param name="db">The context whose migrations to apply.</param>
    /// <param name="onApplied">Gets the name of each migration that was applied, also if a later one fails.</param>
    /// <param name="cancellationToken">Stops the migration that is running, and skips the rest.</param>
    public static async Task MigrateAsync(DbContext db, Action<string> onApplied, CancellationToken cancellationToken)
    {
        // Applying them one at a time would tell which one fails too. But asking EF Core for an older migration
        // that was merged late undoes the newer ones, so this lets it apply all of them, and listens instead.
        var started = new List<string>();
        try
        {
            using (Listen(db, started.Add))
            {
                await db.Database.MigrateAsync(cancellationToken);
            }
        }
        catch (InvalidOperationException exception)
            when (started.Count == 0 && exception.Message.Contains(nameof(RelationalEventId.PendingModelChangesWarning)))
        {
            throw ModelsHaveChanged(db, exception);
        }
        catch (Exception exception) when (started.Count > 0 && exception is not OperationCanceledException)
        {
            var reason = exception.GetBaseException().Message;
            string problem;
            try
            {
                var applied = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToHashSet();
                started.Where(applied.Contains).ToList().ForEach(onApplied);

                // EF Core also runs UseAsyncSeeding, which can fail once every migration is in the database.
                problem = applied.Contains(started[^1])
                    ? $"The migrations were applied, but what EF Core runs after them failed, such as UseAsyncSeeding. {reason}"
                    : $"Migration '{started[^1]}' failed. {reason}";
                if (applied.Count == 0 && await HasModelTableAsync(db, cancellationToken))
                {
                    problem += "\nThe database already has tables for these models, but no migration has been applied to it. "
                        + "If they were made by EnsureCreated(), delete the database and migrate again. To keep its data, see "
                        + "https://github.com/ztrata/dotnet#moving-from-ensurecreated";
                }
            }
            catch (DbException)
            {
                problem = $"Migrating stopped at '{started[^1]}', and the database can't be asked if it was applied. {reason}";
            }

            throw new MigrationException(problem, exception);
        }

        started.ForEach(onApplied);
    }

    public static MigrationException ModelsHaveChanged(DbContext db, Exception? innerException = null) => new(
        $"The models of '{db.GetType().Name}' have changes without a migration. Create one with 'ztrata make:migration <name>'.",
        innerException);

    /// <summary>Calls back with the name of each migration when EF Core starts to apply it.</summary>
    private static IDisposable? Listen(DbContext db, Action<string> onStarted)
    {
        var migrator = db.GetService<IMigrator>();
        var source = db.GetService<IDiagnosticsLogger<DbLoggerCategory.Migrations>>().DiagnosticSource as DiagnosticListener;
        return source?.Subscribe(
            new Observer(value =>
            {
                // Contexts share the source, so another one may be migrating too.
                if (value is MigrationEventData data && ReferenceEquals(data.Migrator, migrator))
                {
                    onStarted(data.Migration.GetType().GetCustomAttribute<MigrationAttribute>()!.Id);
                }
            }),
            static name => name == RelationalEventId.MigrationApplying.Name);
    }

    /// <summary>Asks for each table without EF Core, which would log an error for those that don't exist.</summary>
    private static async Task<bool> HasModelTableAsync(DbContext db, CancellationToken cancellationToken)
    {
        var sql = db.GetService<ISqlGenerationHelper>();
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            foreach (var table in db.Model.GetRelationalModel().Tables)
            {
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = $"SELECT COUNT(*) FROM {sql.DelimitIdentifier(table.Name, table.Schema)} WHERE 1 = 0";
                try
                {
                    await command.ExecuteScalarAsync(cancellationToken);
                    return true;
                }
                catch (DbException)
                {
                }
            }

            return false;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private sealed class Observer(Action<object?> onNext) : IObserver<KeyValuePair<string, object?>>
    {
        public void OnNext(KeyValuePair<string, object?> value) => onNext(value.Value);

        public void OnCompleted()
        {
        }

        public void OnError(Exception error)
        {
        }
    }
}
