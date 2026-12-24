using Microsoft.EntityFrameworkCore;

namespace Ztrata.Data;

/// <summary>What every model has, whatever its key. Inherit from <see cref="Model{TSelf}"/> instead.</summary>
public abstract class Model
{
    private protected Model()
    {
    }

    /// <summary>When the model was first saved, in UTC.</summary>
    public DateTime CreatedAt { get; protected set; }

    /// <summary>When the model was last saved with changes, in UTC.</summary>
    public DateTime UpdatedAt { get; protected set; }

    /// <summary>Set while a model that supports soft deletes is being removed for good.</summary>
    internal bool IsForceDeleting { get; set; }
}

/// <summary>A database model with an <see cref="int"/> key.</summary>
/// <typeparam name="TSelf">The model itself, as in <c>class User : Model&lt;User&gt;</c>.</typeparam>
public abstract class Model<TSelf> : Model<TSelf, int>
    where TSelf : Model<TSelf>;

/// <summary>A database model with a key of your choice.</summary>
/// <typeparam name="TSelf">The model itself, as in <c>class Order : Model&lt;Order, Guid&gt;</c>.</typeparam>
/// <typeparam name="TKey">The type of the key.</typeparam>
public abstract class Model<TSelf, TKey> : Model
    where TSelf : Model<TSelf, TKey>
    where TKey : notnull
{
    public TKey Id { get; set; } = default!;

    /// <summary>Starts a query. Soft-deleted models are left out.</summary>
    public static IQueryable<TSelf> Query(DbContext db) => db.Set<TSelf>();

    /// <summary>Finds a model by its key. Returns null if there is none, or if it is soft-deleted.</summary>
    public static async Task<TSelf?> FindAsync(DbContext db, TKey id, CancellationToken cancellationToken = default)
    {
        var model = await db.Set<TSelf>().FindAsync([id], cancellationToken);

        // A model that is already tracked is returned without running a query, so no filter has been applied to it.
        return model is ISoftDeletes { DeletedAt: not null } ? null : model;
    }

    /// <summary>
    /// Inserts the model if the context isn't tracking it yet, then saves.
    /// Like <see cref="DbContext.SaveChangesAsync(CancellationToken)"/>, this saves every change in the context.
    /// </summary>
    public Task SaveAsync(DbContext db, CancellationToken cancellationToken = default)
    {
        if (db.Entry(this).State == EntityState.Detached)
        {
            db.Add(this);
        }

        return db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Deletes the model, or marks it as deleted if it is <see cref="ISoftDeletes"/>, then saves every change in the context.</summary>
    public Task DeleteAsync(DbContext db, CancellationToken cancellationToken = default)
    {
        if (this is ISoftDeletes model)
        {
            // Not removed from the context, as that would also remove any related models it has loaded.
            SoftDeletes.Attach(db, this);
            model.DeletedAt = Clock.GetUtcNow(db);
        }
        else
        {
            db.Remove(this);
        }

        return db.SaveChangesAsync(cancellationToken);
    }
}
