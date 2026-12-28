using Microsoft.EntityFrameworkCore;

namespace Ztrata.Data;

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
