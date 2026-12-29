using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ztrata.Data;

/// <summary>Used by other Ztrata packages. Not meant to be used from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ModelSources
{
    /// <summary>Finds the context that has a model, among those registered with <c>UseData</c>.</summary>
    public static DbContext GetContext(IServiceProvider services, Type model)
    {
        foreach (var source in services.GetServices<IModelSource>())
        {
            if (source.Context.Model.FindEntityType(model) is not null)
            {
                return source.Context;
            }
        }

        throw new InvalidOperationException(
            $"No DbContext has a '{model}'. Add a DbSet for it, and register the context with options.UseData in AddZtrata.");
    }
}
