using Microsoft.EntityFrameworkCore;

namespace Ztrata.Data;

public static class SoftDeletes
{
    /// <summary>The name of the query filter that leaves out soft-deleted models.</summary>
    public const string FilterName = "Ztrata.SoftDeletes";

    /// <summary>Includes soft-deleted models in a query. Any other query filters still apply.</summary>
    public static IQueryable<T> WithDeleted<T>(this IQueryable<T> query)
        where T : Model, ISoftDeletes =>
        query.IgnoreQueryFilters([FilterName]);

    /// <summary>Brings back a soft-deleted model, then saves every change in the context.</summary>
    public static Task RestoreAsync<T>(this T model, DbContext db, CancellationToken cancellationToken = default)
        where T : Model, ISoftDeletes
    {
        Attach(db, model);
        model.DeletedAt = null;
        return db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Deletes the model's row, then saves every change in the context. This can't be undone.</summary>
    public static async Task ForceDeleteAsync<T>(this T model, DbContext db, CancellationToken cancellationToken = default)
        where T : Model, ISoftDeletes
    {
        model.IsForceDeleting = true;
        try
        {
            db.Remove(model);
            await db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            model.IsForceDeleting = false;
        }
    }

    internal static void Attach(DbContext db, Model model)
    {
        if (db.Entry(model).State == EntityState.Detached)
        {
            db.Attach(model);
        }
    }
}
