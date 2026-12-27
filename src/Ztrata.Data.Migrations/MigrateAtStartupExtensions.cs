using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Ztrata;
using Ztrata.Data.Migrations;

// The same namespace as AddZtrata(), so that Program.cs doesn't need a using for it.
namespace Microsoft.AspNetCore.Builder;

public static class MigrateAtStartupExtensions
{
    /// <summary>
    /// Applies pending migrations when the app starts in development. Does nothing in other environments,
    /// where a bad migration could stop every server from starting. Run <c>ztrata migrate</c> there instead.
    /// </summary>
    public static ZOptions MigrateAtStartup(this ZOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Services.TryAddSingleton(new MigrationContexts(options.Services));
        options.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, StartupMigration>());
        return options;
    }
}
