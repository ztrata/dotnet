using System.CommandLine;

namespace Ztrata.Cli.Commands;

internal sealed class MigrateCommand : AppCommand
{
    private readonly Option<string?> _context = CreateContextOption();
    private readonly Option<bool> _seed = CreateSeedOption();

    public MigrateCommand(string directory) : base(
        directory,
        "migrate",
        "Apply the migrations that the database doesn't have yet",
        package: "Ztrata.Data.Migrations",
        failure: "Could not migrate the database.",
        force: "Run the seeders even in Production. Migrating doesn't need it")
    {
        Add(_context);
        Add(_seed);
    }

    /// <summary>Shared by every command for migrations.</summary>
    public static Option<string?> CreateContextOption() => new("--context", "-c")
    {
        Description = "The class name of the DbContext to use. Only needed if more than one has migrations",
    };

    /// <summary>Shared by the commands that can also seed.</summary>
    public static Option<bool> CreateSeedOption() => new("--seed") { Description = "Run the app's seeders afterwards" };

    public static string[] GetContextArguments(string? context) => context is null ? [] : ["--context", context];

    public static string[] GetArguments(string? context, bool seed) =>
        [.. GetContextArguments(context), .. seed ? ["--seed"] : Array.Empty<string>()];

    protected override string[] GetArguments(ParseResult result) =>
        GetArguments(result.GetValue(_context), result.GetValue(_seed));
}
