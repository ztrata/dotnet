using System.CommandLine;
using System.Text;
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
        var force = result.GetValue(_force);
        if (files.FirstOrDefault(file => Directory.Exists(Path.Combine(project.Directory, file.Path))) is { } folder)
        {
            throw new CliException($"{folder.Path} is a folder, so the file can't be created.");
        }

        var existing = files.Select(static file => file.Path).Where(path => File.Exists(Path.Combine(project.Directory, path))).ToArray();
        if (!force && existing.Length > 0)
        {
            throw AlreadyExists(existing);
        }

        // Creates all the content first, as that can fail too.
        var rootNamespace = await project.GetRootNamespaceAsync(cancellationToken);
        var contents = files.Select(file => file.GetContent(rootNamespace).ReplaceLineEndings() + Environment.NewLine).ToArray();
        await WriteAsync(project.Directory, files, contents, force, cancellationToken);
        foreach (var file in files)
        {
            await result.InvocationConfiguration.Output.WriteLineAsync($"Created {file.Path}{file.Note}");
        }
    }

    /// <summary>Opens every file before writing to any, and deletes the ones it added if something fails.</summary>
    private static async Task WriteAsync(
        string directory, IReadOnlyList<SourceFile> files, string[] contents, bool force, CancellationToken cancellationToken)
    {
        var streams = new List<FileStream>();
        var added = new List<string>();
        var succeeded = false;
        try
        {
            foreach (var file in files)
            {
                var path = Path.Combine(directory, file.Path);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                try
                {
                    // Fails if the file exists, even if another command added it after the first check.
                    streams.Add(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None));
                    added.Add(path);
                }
                catch (IOException) when (File.Exists(path))
                {
                    streams.Add(force
                        ? new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None)
                        : throw AlreadyExists(file.Path));
                }
            }

            foreach (var (stream, content) in streams.Zip(contents))
            {
                stream.SetLength(0);
                await stream.WriteAsync(Encoding.UTF8.GetBytes(content), cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            succeeded = true;
        }
        finally
        {
            foreach (var stream in streams)
            {
                await stream.DisposeAsync();
            }

            if (!succeeded)
            {
                added.ForEach(File.Delete);
            }
        }
    }

    private static CliException AlreadyExists(params string[] paths) => new(paths.Length == 1
        ? $"{paths[0]} already exists. Use --force to replace it."
        : $"{string.Join(" and ", paths)} already exist. Use --force to replace them.");
}
