using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Ztrata.Data;

public static class DataExtensions
{
    /// <summary>
    /// Turns on timestamps and soft deletes for a context that is created in another way, such as in a test.
    /// <c>UseData</c> already does this.
    /// </summary>
    public static DbContextOptionsBuilder UseZtrata(this DbContextOptionsBuilder options)
    {
        ((IDbContextOptionsBuilderInfrastructure)options).AddOrUpdateExtension(
            options.Options.FindExtension<DataOptionsExtension>() ?? new DataOptionsExtension());
        return options;
    }
}
