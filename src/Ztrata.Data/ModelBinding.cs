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
        where TKey : notnull
    {
        foreach (var source in context.RequestServices.GetServices<IModelSource>())
        {
            if (source.Context.Model.FindEntityType(typeof(TModel)) is not null)
            {
                return Model<TModel, TKey>.FindAsync(source.Context, id, context.RequestAborted);
            }
        }

        throw new InvalidOperationException(
            $"No DbContext has a '{typeof(TModel)}'. Add a DbSet for it, and register the context with AddZtrataData.");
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
