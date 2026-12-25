using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ztrata.Data;

/// <summary>Used by the endpoints Ztrata generates. Not meant to be called from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ModelBinding
{
    public static Task<TModel?> FindAsync<TModel, TKey>(HttpContext context, TKey id)
        where TModel : Model<TModel, TKey>
        where TKey : notnull =>
        Model<TModel, TKey>.FindAsync(GetContext<TModel>(context), id, context.RequestAborted);

    /// <summary>Finds a model that belongs to the one before it in the route. Without that one, there is nothing to find.</summary>
    public static async Task<TModel?> FindAsync<TModel, TKey, TParent>(HttpContext context, TKey id, TParent? parent)
        where TModel : Model<TModel, TKey>
        where TKey : notnull
        where TParent : Model
    {
        var db = GetContext<TModel>(context);
        var belongsAsync = ModelRelationship.Find<TParent, TModel>(db);

        return parent is not null
            && await Model<TModel, TKey>.FindAsync(db, id, context.RequestAborted) is { } model
            && await belongsAsync(parent, model, context.RequestAborted)
                ? model
                : null;
    }

    private static DbContext GetContext<TModel>(HttpContext context)
    {
        foreach (var source in context.RequestServices.GetServices<IModelSource>())
        {
            if (source.Context.Model.FindEntityType(typeof(TModel)) is not null)
            {
                return source.Context;
            }
        }

        throw new InvalidOperationException(
            $"No DbContext has a '{typeof(TModel)}'. Add a DbSet for it, and register the context with options.UseData in AddZtrata.");
    }

    public static Task RejectAsync(HttpContext context, string name) =>
        TypedResults.Problem($"'{name}' was not found.", statusCode: StatusCodes.Status404NotFound).ExecuteAsync(context);
}

/// <summary>A context that routes can load models from.</summary>
internal interface IModelSource
{
    DbContext Context { get; }
}

internal sealed class ModelSource<TContext>(TContext context) : IModelSource
    where TContext : DbContext
{
    public DbContext Context => context;
}
