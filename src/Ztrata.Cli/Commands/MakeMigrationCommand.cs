using System.CommandLine;
using System.Text.Json;
using Ztrata.Cli.Scaffolding;

namespace Ztrata.Cli.Commands;

/// <summary>Creates a migration with <c>dotnet ef</c>, which knows how to compare the models with the last one.</summary>
internal sealed class MakeMigrationCommand : ZCommand
{
    private const string DesignPackage = "Microsoft.EntityFrameworkCore.Design";

    private readonly string _directory;
    private readonly RunDotNet _run;
    private readonly Argument<string> _name = new("name") { Description = "What the migration does, such as AddPosts" };
    private readonly Option<bool> _empty = new("--empty")
    {
        Description = "Create the migration even if the models haven't changed, to write it by hand",
    };
    private readonly Option<string?> _context = new("--context", "-c")
    {
        Description = "The class name of the DbContext to use. Only needed if the app has more than one",
    };
    private readonly Option<string?> _framework = AppCommand.CreateFrameworkOption();

    /// <param name="directory">The folder to look for the app in.</param>
    /// <param name="run">Runs <c>dotnet</c>, so that tests don't need the <c>dotnet ef</c> tool.</param>
    public MakeMigrationCommand(string directory, RunDotNet? run = null)
        : base("make:migration", "Add a migration for the changes to the models")
    {
        _directory = directory;
        _run = run ?? DotNet.RunAsync;
        Add(_name);
        Add(_empty);
        Add(_context);
        Add(_framework);
    }

    protected override async Task RunAsync(ParseResult result, CancellationToken cancellationToken)
    {
        var name = GetClassName(result.GetRequiredValue(_name));
        var context = result.GetValue(_context);
        if (context == "*")
        {
            throw new CliException("Give the class name of one DbContext, since '*' means all of them.");
        }

        var project = Project.Find(_directory);
        var framework = await project.ChooseFrameworkAsync(result.GetValue(_framework), cancellationToken);
        string[] options =
        [
            .. MigrateCommand.GetContextArguments(context),
            .. framework is null ? Array.Empty<string>() : ["--framework", framework],
            "--no-build", "--no-color", "--prefix-output",
        ];
        Task<DotNetResult> RunAsync(params string[] arguments) => _run(project.Directory, arguments, cancellationToken);

        if ((await RunAsync("ef", "--version")).ExitCode != 0)
        {
            throw new CliException(
                "This needs the 'dotnet ef' tool. Add it with 'dotnet tool install --global dotnet-ef', "
                + "or run 'dotnet tool restore' if your project already lists it.");
        }

        (await RunAsync(project.GetBuildArguments(framework))).ThrowIfFailed($"Could not build '{Path.GetFileName(project.FilePath)}'.");

        // This fails if there are changes, but also if anything else is wrong. Adding the migration then says what.
        var output = result.InvocationConfiguration.Output;
        if (!result.GetValue(_empty)
            && (await RunAsync(["ef", "migrations", "has-pending-model-changes", .. options])).ExitCode == 0)
        {
            await output.WriteLineAsync(
                "The models haven't changed since the last migration, so there is nothing to add. Use --empty to write a migration by hand.");
            return;
        }

        var existing = project.EnumerateSourceFiles().ToHashSet();
        var added = await RunAsync(["ef", "migrations", "add", name, "--json", .. options]);
        if (added.ExitCode != 0)
        {
            throw new CliException(Explain(added));
        }

        using var files = JsonDocument.Parse(string.Join('\n', ReadLines(added, "data:")));
        foreach (var file in files.RootElement.EnumerateObject().Select(static file => file.Value.GetString()).OfType<string>())
        {
            var path = Path.GetRelativePath(project.Directory, file).Replace('\\', '/');
            await output.WriteLineAsync($"{(existing.Contains(file) ? "Updated" : "Created")} {path}");
        }

        foreach (var warning in ReadLines(added, "warn:"))
        {
            await output.WriteLineAsync($"Warning: {warning}");
        }
    }

    private static string GetClassName(string name)
    {
        // Starting with a capital also rules out C# keywords.
        return Identifier.IsValid(name)
            ? char.ToUpperInvariant(name[0]) + name[1..]
            : throw new CliException($"'{name}' is not a valid class name. Start with a letter, and use only letters, digits and '_'.");
    }

    private static string Explain(DotNetResult result)
    {
        var errors = string.Join('\n', ReadLines(result, "error:"));
        var problem = $"Could not create the migration.\n{(errors.Length > 0 ? errors : $"{result.Output}{result.Error}".Trim())}";
        return problem.Contains(DesignPackage, StringComparison.Ordinal)
            ? $"{problem}\nAdd it with 'dotnet add package {DesignPackage}'."
            : problem;
    }

    /// <summary>
    /// Reads what <c>dotnet ef</c> itself wrote at one level. It pads the level to the same width every time,
    /// which tells it apart from the app's own output, such as <c>warn: Microsoft.Hosting</c>.
    /// </summary>
    private static IEnumerable<string> ReadLines(DotNetResult result, string level)
    {
        var prefix = level.PadRight(9);
        return result.Output.Split('\n')
            .Select(static line => line.TrimEnd('\r'))
            .Where(line => line.StartsWith(prefix, StringComparison.Ordinal))
            .Select(line => line[prefix.Length..]);
    }
}
