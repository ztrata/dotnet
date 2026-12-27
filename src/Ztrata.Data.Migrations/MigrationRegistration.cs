using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Ztrata.Commands;

namespace Ztrata.Data.Migrations;

/// <summary>Used by the code Ztrata generates. Not meant to be called from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class MigrationRegistration
{
    public static void AddMigrations(IServiceCollection services) => services
        .AddAppCommand<MigrateCommand>("migrate")
        .AddAppCommand<MigrateStatusCommand>("migrate:status");
}
