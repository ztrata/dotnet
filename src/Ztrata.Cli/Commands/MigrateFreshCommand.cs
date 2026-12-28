using System.CommandLine;

namespace Ztrata.Cli.Commands;

internal sealed class MigrateFreshCommand : AppCommand
{
    private readonly Option<string?> _context = MigrateCommand.CreateContextOption();
    private readonly Option<bool> _seed = MigrateCommand.CreateSeedOption();

    public MigrateFreshCommand(string directory) : base(
        directory,
        "migrate:fresh",
        "Drop the database with all of its data, and apply every migration again",
        package: "Ztrata.Data.Migrations",
        failure: "Could not start again with an empty database.",
        force: "Drop the database even in Production")
    {
        Add(_context);
        Add(_seed);
    }

    protected override string[] GetArguments(ParseResult result) =>
        MigrateCommand.GetArguments(result.GetValue(_context), result.GetValue(_seed));
}
