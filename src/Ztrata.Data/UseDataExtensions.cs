using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ztrata;
using Ztrata.Data;

// The same namespace as AddZtrata(), so that Program.cs doesn't need a using for it.
namespace Microsoft.AspNetCore.Builder;

public static class UseDataExtensions
{
    /// <summary>Registers a <c>DbContext</c>, and lets routes load the models in it. Call it once for each context.</summary>
    /// <param name="configure">Chooses the database, as with <c>AddDbContext</c>.</param>
    public static ZOptions UseData<TContext>(this ZOptions options, Action<DbContextOptionsBuilder> configure)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(configure);

        options.Services.AddDbContext<TContext>(db =>
        {
            configure(db);
            db.UseZtrata();
        });
        options.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IModelSource, ModelSource<TContext>>());
        return options;
    }
}
