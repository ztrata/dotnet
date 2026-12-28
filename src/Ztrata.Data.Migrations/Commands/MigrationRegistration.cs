using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ztrata.Commands;

namespace Ztrata.Data.Migrations;

/// <summary>Used by the code Ztrata generates. Not meant to be called from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class MigrationRegistration
{
    public static void AddMigrations(IServiceCollection services)
    {
        services.TryAddSingleton(new MigrationContexts(services));
        services
            .AddAppCommand<MigrateCommand>("migrate")
            .AddAppCommand<MigrateStatusCommand>("migrate:status")
            .AddAppCommand<MigrateRollbackCommand>("migrate:rollback")
            .AddAppCommand<MigrateFreshCommand>("migrate:fresh");
    }
}
