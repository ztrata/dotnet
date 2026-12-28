using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Ztrata.Data;

/// <summary>Turns deletes into soft deletes, for models that support them.</summary>
internal static class SoftDeleteChanges
{
    public static void Apply(DbContext db, DateTime now)
    {
        var entries = db.ChangeTracker.Entries().ToArray();
        var softDeleted = entries
            .Where(static entry => entry is { State: EntityState.Deleted, Entity: Model { IsForceDeleting: false } and ISoftDeletes })
            .ToArray();
        if (softDeleted.Length > 0)
        {
            EnsureNothingElseIsLost(softDeleted, entries);
            foreach (var entry in softDeleted)
            {
                SoftDelete(entry, now);
            }
        }
    }

    private static void SoftDelete(EntityEntry entry, DateTime now)
    {
        entry.State = EntityState.Unchanged;
        ((ISoftDeletes)entry.Entity).DeletedAt = now;
        entry.DetectChanges();
        RestoreOwned(entry);
    }

    /// <summary>Owned types are part of a model, but EF Core removes them as if they were related to it.</summary>
    private static void RestoreOwned(EntityEntry owner)
    {
        var references = owner.References.Select(static reference => reference.TargetEntry);
        var items = owner.Collections.SelectMany(static collection =>
            collection.CurrentValue?.Cast<object>().Select(collection.FindEntry) ?? []);

        foreach (var owned in references.Concat(items).OfType<EntityEntry>().ToArray())
        {
            if (owned.State == EntityState.Deleted && owned.Metadata.IsOwned())
            {
                owned.State = EntityState.Unchanged;
                RestoreOwned(owned);
            }
        }
    }

    /// <summary>
    /// Removing a model also deletes the related models that are loaded and depend on it, or clears their foreign key.
    /// That must not happen when the model itself is only soft-deleted.
    /// </summary>
    private static void EnsureNothingElseIsLost(EntityEntry[] softDeleted, EntityEntry[] entries)
    {
        foreach (var dependent in entries.Where(static entry => entry.State is EntityState.Deleted or EntityState.Modified))
        {
            foreach (var foreignKey in dependent.Metadata.GetForeignKeys().Where(static foreignKey => !foreignKey.IsOwnership))
            {
                var properties = foreignKey.Properties.Select(property => dependent.Property(property.Name)).ToArray();
                var isLost = dependent.State == EntityState.Deleted
                    ? foreignKey.DeleteBehavior is DeleteBehavior.Cascade or DeleteBehavior.ClientCascade
                    : properties.Any(static property => property.CurrentValue is null && property.OriginalValue is not null);
                if (!isLost)
                {
                    continue;
                }

                var principal = softDeleted.FirstOrDefault(entry =>
                    entry.Entity != dependent.Entity
                    && foreignKey.PrincipalEntityType.IsAssignableFrom(entry.Metadata)
                    && foreignKey.PrincipalKey.Properties
                        .Select(property => entry.Property(property.Name).OriginalValue)
                        .SequenceEqual(properties.Select(static property => property.OriginalValue)));
                if (principal is not null)
                {
                    throw new InvalidOperationException(
                        $"Removing '{principal.Metadata.DisplayName()}' would also delete or unlink the related '{dependent.Metadata.DisplayName()}' that is loaded, " +
                        "even though it is only soft-deleted itself. Call DeleteAsync on the model to leave related models alone, " +
                        "or save the changes to them first.");
                }
            }
        }
    }
}
