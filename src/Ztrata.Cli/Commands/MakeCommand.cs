using System.CommandLine;
using Ztrata.Cli.Scaffolding;

namespace Ztrata.Cli.Commands;

/// <summary>A command that adds a source file to the nearest project.</summary>
internal abstract class MakeCommand : ZtrataCommand
{
    private readonly string _directory;
    private readonly Argument<string> _name;
    private readonly Option<bool> _force = new("--force") { Description = "Replace the file if it exists" };

    protected MakeCommand(string name, string description, string argument, string argumentDescription, string directory)
        : base(name, description)
    {
        _directory = directory;
        _name = new(argument) { Description = argumentDescription };
        Add(_name);
        Add(_force);
    }

    protected abstract SourceFile CreateFile(string name, ParseResult result);

    protected override async Task RunAsync(ParseResult result, CancellationToken cancellationToken)
    {
        var file = CreateFile(result.GetRequiredValue(_name), result);
        var project = Project.Find(_directory);
        var path = Path.Combine(project.Directory, file.Path);
        var force = result.GetValue(_force);
        if (!force && File.Exists(path))
        {
            throw new CliException($"{file.Path} already exists. Use --force to replace it.");
        }

        var content = file.GetContent(await project.GetRootNamespaceAsync(cancellationToken));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, content.ReplaceLineEndings() + Environment.NewLine, cancellationToken);

        await result.InvocationConfiguration.Output.WriteLineAsync($"Created {file.Path}{file.Note}");
    }
}
