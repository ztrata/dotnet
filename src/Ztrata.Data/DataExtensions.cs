using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ztrata.Data;

public static class DataExtensions
{
    /// <summary>Registers a <c>DbContext</c>, and lets routes load the models in it.</summary>
    /// <param name="configure">Chooses the database, as with <c>AddDbContext</c>.</param>
    public static IServiceCollection AddZtrataData<TContext>(this IServiceCollection services, Action<DbContextOptionsBuilder> configure)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(configure);

        services.AddDbContext<TContext>(options =>
        {
            configure(options);
            options.UseZtrata();
        });
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IModelSource, ModelSource<TContext>>());
        return services;
    }

    /// <summary>
    /// Turns on timestamps and soft deletes for a context that is created in another way, such as in a test.
    /// <see cref="AddZtrataData"/> already does this.
    /// </summary>
    public static DbContextOptionsBuilder UseZtrata(this DbContextOptionsBuilder options)
    {
        ((IDbContextOptionsBuilderInfrastructure)options).AddOrUpdateExtension(
            options.Options.FindExtension<DataOptionsExtension>() ?? new DataOptionsExtension());
        return options;
    }
}
