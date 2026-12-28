using System.CommandLine;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using Ztrata.Cli.Scaffolding;

namespace Ztrata.Cli.Commands;

/// <summary>
/// A command that a package handles inside the app. This builds the app and starts it with a request for the command,
/// which <c>Ztrata.Commands.AppCommandRunner</c> passes on to the package's <c>IAppCommand</c> with the same name.
/// </summary>
internal abstract class AppCommand : ZCommand
{
    private readonly string _directory;
    private readonly string _package;
    private readonly string _failure;
    private readonly Option<bool>? _force;
    private readonly Option<string?> _framework = CreateFrameworkOption();

    /// <param name="directory">The folder to look for the app in.</param>
    /// <param name="name">What the package calls the command too.</param>
    /// <param name="description">Shown in the tool's help.</param>
    /// <param name="package">The package that handles the command.</param>
    /// <param name="failure">Shown above the app's output if the command fails.</param>
    /// <param name="force">Describes <c>--force</c>, for commands that can refuse to run in Production.</param>
    protected AppCommand(
        string directory, string name, string description, string package, string failure, string? force = null)
        : base(name, description)
    {
        _directory = directory;
        _package = package;
        _failure = failure;
        Add(_framework);
        if (force is not null)
        {
            Add(_force = new("--force") { Description = force });
        }
    }

    /// <summary>Shared by every command that builds the app.</summary>
    public static Option<string?> CreateFrameworkOption() => new("--framework", "-f")
    {
        Description = "The target framework to use, such as net10.0. Only needed if the project has more than one",
    };

    /// <summary>What to pass on to the package.</summary>
    protected virtual string[] GetArguments(ParseResult result) => [];

    protected override async Task RunAsync(ParseResult result, CancellationToken cancellationToken)
    {
        var project = Project.Find(_directory);
        var name = Path.GetFileName(project.FilePath);
        var framework = await project.ChooseFrameworkAsync(result.GetValue(_framework), cancellationToken);
        string[] frameworkArguments = framework is null ? [] : ["--framework", framework];

        var built = await DotNet.RunAsync(project.Directory, project.GetBuildArguments(framework), cancellationToken);
        built.ThrowIfFailed($"Could not build '{name}'.");
        CheckPackages(await project.GetOutputFolderAsync(framework, cancellationToken), name);

        var environment = new Dictionary<string, string>
        {
            ["ZTRATA_COMMAND"] = Name,
            ["ZTRATA_COMMAND_ARGUMENTS"] = JsonSerializer.Serialize(GetArguments(result)),
            ["ZTRATA_COMMAND_FORCE"] = _force is not null && result.GetValue(_force) ? "1" : "0",

            // Every query would be logged otherwise.
            ["Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command"] = "Warning",
        };

        var ran = await DotNet.RunAsync(
            project.Directory,
            ["run", "--project", project.FilePath, "--no-build", .. frameworkArguments],
            cancellationToken,
            environment);
        ran.ThrowIfFailed(_failure);
        await result.InvocationConfiguration.Output.WriteLineAsync(ran.Output.Trim());
    }

    /// <summary>
    /// Without the right packages nothing would handle the request, so the app would just start and never finish.
    /// Looks at what was built, so that packages that come with another project or package count too.
    /// </summary>
    private void CheckPackages(string folder, string project)
    {
        if (!File.Exists(Path.Combine(folder, _package + ".dll")))
        {
            throw new CliException($"'{project}' doesn't use {_package}. Add it with 'dotnet add package {_package} --prerelease'.");
        }

        if (!HandlesCommands(Path.Combine(folder, "Ztrata.dll")))
        {
            throw new CliException(
                $"'{project}' uses a version of Ztrata that is too old for this tool. Update its Ztrata packages, and try again.");
        }
    }

    private static bool HandlesCommands(string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        using var file = new PEReader(File.OpenRead(path));
        var metadata = file.GetMetadataReader();
        return metadata.TypeDefinitions.Select(metadata.GetTypeDefinition).Any(type =>
            metadata.StringComparer.Equals(type.Name, "AppCommandRunner")
            && metadata.StringComparer.Equals(type.Namespace, "Ztrata.Commands"));
    }
}
