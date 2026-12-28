using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Ztrata.Data.Migrations;

/// <summary>Undoes the latest migrations, and explains what went wrong if one can't be undone.</summary>
internal static class DatabaseRollback
{
    /// <param name="db">The context whose migrations to undo.</param>
    /// <param name="steps">How many to undo. Undoes all of them if there are fewer.</param>
    /// <param name="onUndone">Gets the name of each migration that was undone, also if a later one fails.</param>
    /// <param name="cancellationToken">Stops the migration that is being undone, and skips the rest.</param>
    /// <returns>A warning if everything was undone, but something else failed after that.</returns>
    public static async Task<string?> UndoAsync(
        DbContext db, int steps, Action<string> onUndone, CancellationToken cancellationToken)
    {
        // EF Core compares names in the same way.
        var names = StringComparer.OrdinalIgnoreCase;
        var known = db.Database.GetMigrations().ToHashSet(names);
        var applied = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).OrderDescending(names).ToArray();
        var undo = applied.Take(steps).ToArray();
        if (undo.Length == 0)
        {
            return null;
        }

        // EF Core would skip these, and undo older ones that they may depend on.
        if (undo.FirstOrDefault(name => !known.Contains(name)) is { } unknown)
        {
            throw new MigrationException(
                $"Migration '{unknown}' can't be undone, as it is not in this app. Nothing was undone. "
                + "It may be on another branch, or its file was deleted.");
        }

        // EF Core can only be told which migration to go back to. It then also applies older ones that are pending.
        var target = applied.Skip(steps).FirstOrDefault(known.Contains);
        if (target is not null
            && known.Except(applied, names).Where(name => names.Compare(name, target) < 0).Order(names).FirstOrDefault() is { } pending)
        {
            throw new MigrationException(
                $"Undoing this would also apply '{pending}', which is pending but older than '{target}'. Nothing was undone. "
                + "Run 'ztrata migrate' first, and then try again.");
        }

        try
        {
            await db.Database.MigrateAsync(target ?? Migration.InitialDatabase, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var reason = exception.GetBaseException().Message;
            HashSet<string> left;
            try
            {
                left = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToHashSet(names);
            }
            catch (DbException)
            {
                throw new MigrationException(
                    $"Undoing the migrations stopped, and the database can't be asked which ones are left. {reason}", exception);
            }

            undo.Where(name => !left.Contains(name)).ToList().ForEach(onUndone);
            if (undo.FirstOrDefault(left.Contains) is { } failed)
            {
                throw new MigrationException($"Migration '{failed}' could not be undone. {reason}", exception);
            }

            // EF Core also runs UseAsyncSeeding after undoing, which often needs a table that is now gone.
            return $"The migrations were undone, but what EF Core runs after that failed, such as UseAsyncSeeding. {reason}";
        }

        Array.ForEach(undo, onUndone);
        return null;
    }
}
