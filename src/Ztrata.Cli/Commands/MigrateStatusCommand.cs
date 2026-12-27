using System.CommandLine;

namespace Ztrata.Cli.Commands;

internal sealed class MigrateStatusCommand : AppCommand
{
    private readonly Option<string?> _context = MigrateCommand.CreateContextOption();

    public MigrateStatusCommand(string directory) : base(
        directory,
        "migrate:status",
        "List applied and pending migrations",
        package: "Ztrata.Data.Migrations",
        failure: "Could not read the status of the migrations.") => Add(_context);

    protected override string[] GetArguments(ParseResult result) =>
        MigrateCommand.GetContextArguments(result.GetValue(_context));
}
