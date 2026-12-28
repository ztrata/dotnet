using System.CommandLine;

namespace Ztrata.Cli.Commands;

internal sealed class MigrateRollbackCommand : AppCommand
{
    private readonly Option<string?> _context = MigrateCommand.CreateContextOption();
    private readonly Option<int> _step = new("--step")
    {
        Description = "How many migrations to undo",
        DefaultValueFactory = static _ => 1,
    };

    public MigrateRollbackCommand(string directory) : base(
        directory,
        "migrate:rollback",
        "Undo the latest migration, which can delete data",
        package: "Ztrata.Data.Migrations",
        failure: "Could not undo the migrations.",
        force: "Undo migrations even in Production")
    {
        // The app checks this too, but only once it has been built.
        _step.Validators.Add(static result =>
        {
            if (result.Tokens is [var token] && int.TryParse(token.Value, out var step) && step < 1)
            {
                result.AddError("--step needs a whole number that is 1 or more.");
            }
        });
        Add(_context);
        Add(_step);
    }

    protected override string[] GetArguments(ParseResult result) =>
        [.. MigrateCommand.GetContextArguments(result.GetValue(_context)), "--step", $"{result.GetValue(_step)}"];
}
