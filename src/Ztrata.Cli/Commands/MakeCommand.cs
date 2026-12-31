using System.CommandLine;
using Ztrata.Cli.Scaffolding;

namespace Ztrata.Cli.Commands;

/// <summary>A command that adds source files to the nearest project.</summary>
internal abstract class MakeCommand : ZCommand
{
    private readonly string _directory;
    private readonly Argument<string> _name;
    private readonly Option<bool> _force = new("--force") { Description = "Replace files that exist" };

    protected MakeCommand(string name, string description, string argument, string argumentDescription, string directory)
        : base(name, description)
    {
        _directory = directory;
        _name = new(argument) { Description = argumentDescription };
        Add(_name);
        Add(_force);
    }

    /// <summary>Describes the files to add. If any of them exists, none are written without <c>--force</c>.</summary>
    protected abstract IReadOnlyList<SourceFile> CreateFiles(string name, ParseResult result);

    protected override async Task RunAsync(ParseResult result, CancellationToken cancellationToken)
    {
        var files = CreateFiles(result.GetRequiredValue(_name), result);
        var project = Project.Find(_directory);
        if (!result.GetValue(_force))
        {
            var existing = files.Select(static file => file.Path).Where(path => File.Exists(Path.Combine(project.Directory, path))).ToArray();
            if (existing.Length > 0)
            {
                throw new CliException(existing.Length == 1
                    ? $"{existing[0]} already exists. Use --force to replace it."
                    : $"{string.Join(" and ", existing)} already exist. Use --force to replace them.");
            }
        }

        // Creates all the content first, as that can fail too.
        var rootNamespace = await project.GetRootNamespaceAsync(cancellationToken);
        var contents = files.Select(file => file.GetContent(rootNamespace)).ToArray();
        foreach (var (file, content) in files.Zip(contents))
        {
            var path = Path.Combine(project.Directory, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, content.ReplaceLineEndings() + Environment.NewLine, cancellationToken);
            await result.InvocationConfiguration.Output.WriteLineAsync($"Created {file.Path}{file.Note}");
        }
    }
}
