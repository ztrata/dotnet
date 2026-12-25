using System.CommandLine;
using Ztrata.Cli.Scaffolding;

namespace Ztrata.Cli.Commands;

/// <summary>Builds the app and starts it with a request to seed, which <c>Ztrata.Data.Seeding</c> handles in the app.</summary>
internal sealed class DbSeedCommand : ZCommand
{
    private const string Package = "Ztrata.Data.Seeding";

    private readonly string _directory;
    private readonly Argument<string[]> _seeders = new("seeders")
    {
        Description = "The class names of the seeders to run, such as UserSeeder (all of them if left out)",
        Arity = ArgumentArity.ZeroOrMore,
    };

    private readonly Option<bool> _force = new("--force") { Description = "Seed the database even in Production" };

    public DbSeedCommand(string directory) : base("db:seed", "Fill the database using the app's seeders")
    {
        _directory = directory;
        Add(_seeders);
        Add(_force);
    }

    protected override async Task RunAsync(ParseResult result, CancellationToken cancellationToken)
    {
        var project = Project.Find(_directory);
        var name = Path.GetFileName(project.FilePath);
        var built = await DotNet.RunAsync(
            project.Directory, ["build", project.FilePath, "-nologo", "-v", "quiet"], cancellationToken);
        built.ThrowIfFailed($"Could not build '{name}'.");

        // Without the package nothing would handle the request, so the app would just start and never finish.
        if (!await UsesSeedingAsync(project, cancellationToken))
        {
            throw new CliException($"'{name}' doesn't use {Package}. Add it with 'dotnet add package {Package} --prerelease'.");
        }

        var seeders = result.GetValue(_seeders) ?? [];
        var environment = new Dictionary<string, string>
        {
            ["ZTRATA_SEED"] = seeders.Length == 0 ? "*" : string.Join(';', seeders),
            ["ZTRATA_SEED_FORCE"] = result.GetValue(_force) ? "1" : "0",

            // Every insert would be logged otherwise.
            ["Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command"] = "Warning",
        };

        var seeded = await DotNet.RunAsync(
            project.Directory, ["run", "--project", project.FilePath, "--no-build"], cancellationToken, environment);
        seeded.ThrowIfFailed("Could not seed the database.");
        await result.InvocationConfiguration.Output.WriteLineAsync(seeded.Output.Trim());
    }

    /// <summary>Looks at what was built, so that packages that come with another project or package count too.</summary>
    private static async Task<bool> UsesSeedingAsync(Project project, CancellationToken cancellationToken)
    {
        var result = await DotNet.RunAsync(
            project.Directory, ["msbuild", project.FilePath, "-getProperty:TargetPath"], cancellationToken);
        result.ThrowIfFailed($"Could not read '{Path.GetFileName(project.FilePath)}'.");

        return Path.GetDirectoryName(result.Output.Trim()) is { Length: > 0 } folder
            ? File.Exists(Path.Combine(folder, Package + ".dll"))
            : throw new CliException("Projects with more than one target framework can't be seeded yet.");
    }
}
