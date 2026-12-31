using System.CommandLine;

namespace Ztrata.Cli.Commands;

public sealed class ZRootCommand : RootCommand
{
    /// <param name="directory">The folder to work in. Uses the current one if left out.</param>
    public ZRootCommand(string? directory = null) : base("Ztrata CLI")
    {
        directory ??= Directory.GetCurrentDirectory();
        Add(new NewCommand(directory));
        Add(new MakeRouteCommand(directory));
        Add(new MakeServiceCommand(directory));
        Add(new MakeJobCommand(directory));
        Add(new MakeMailCommand(directory));
        Add(new MakeFactoryCommand(directory));
        Add(new MakeMigrationCommand(directory));
        Add(new DbSeedCommand(directory));
        Add(new MigrateCommand(directory));
        Add(new MigrateStatusCommand(directory));
        Add(new MigrateRollbackCommand(directory));
        Add(new MigrateFreshCommand(directory));
    }
}
