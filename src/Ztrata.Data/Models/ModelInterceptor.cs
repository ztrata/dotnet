using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ztrata.Data;

/// <summary>Sets timestamps, and applies soft deletes, just before changes are saved.</summary>
internal sealed class ModelInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Prepare(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Prepare(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void Prepare(DbContext? db)
    {
        if (db is null)
        {
            return;
        }

        var now = Clock.GetUtcNow(db);

        // First, since a model that is soft-deleted has also been updated.
        SoftDeleteChanges.Apply(db, now);
        foreach (var entry in db.ChangeTracker.Entries<Model>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(static model => model.CreatedAt).CurrentValue = now;
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Property(static model => model.UpdatedAt).CurrentValue = now;
            }
        }
    }
}
