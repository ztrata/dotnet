using System.CommandLine;

namespace Ztrata.Cli.Commands;

internal sealed class DbSeedCommand : AppCommand
{
    private readonly Argument<string[]> _seeders = new("seeders")
    {
        Description = "The class names of the seeders to run, such as UserSeeder (all of them if left out)",
        Arity = ArgumentArity.ZeroOrMore,
    };

    public DbSeedCommand(string directory) : base(
        directory,
        "db:seed",
        "Fill the database using the app's seeders",
        package: "Ztrata.Data.Seeding",
        failure: "Could not seed the database.",
        force: "Seed the database even in Production") => Add(_seeders);

    protected override string[] GetArguments(ParseResult result) => result.GetValue(_seeders) ?? [];
}
