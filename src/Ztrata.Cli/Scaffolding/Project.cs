using System.IO.Enumeration;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Ztrata.Cli.Scaffolding;

internal sealed record Project(string FilePath)
{
    public string Directory => Path.GetDirectoryName(FilePath)!;

    /// <summary>Finds the project that a folder belongs to.</summary>
    public static Project Find(string directory)
    {
        for (var folder = new DirectoryInfo(directory); folder is not null; folder = folder.Parent)
        {
            switch (folder.GetFiles("*.csproj"))
            {
                case [var file]:
                    return new(file.FullName);
                case { Length: > 1 }:
                    throw new CliException($"'{folder.FullName}' has more than one project, so it is not clear which to use.");
            }
        }

        throw new CliException("There is no project here. Run this from an app's folder, or create an app with 'ztrata new'.");
    }

    /// <summary>Asks MSBuild, since the namespace can also be set outside the project file.</summary>
    public async Task<string> GetRootNamespaceAsync(CancellationToken cancellationToken)
    {
        var result = await DotNet.RunAsync(Directory, ["msbuild", FilePath, "-getProperty:RootNamespace"], cancellationToken);
        result.ThrowIfFailed($"Could not read '{Path.GetFileName(FilePath)}'.");
        return Identifier.ToNamespace(result.Output.Trim());
    }

    /// <summary>Checks the target framework that was asked for, which can only be left out if there is no choice.</summary>
    /// <returns>Null if the project has a single one, and it wasn't asked for.</returns>
    public async Task<string?> ChooseFrameworkAsync(string? requested, CancellationToken cancellationToken)
    {
        var name = Path.GetFileName(FilePath);
        var result = await DotNet.RunAsync(
            Directory,
            ["msbuild", FilePath, "-getProperty:TargetFramework", "-getProperty:TargetFrameworks"],
            cancellationToken);
        result.ThrowIfFailed($"Could not read '{name}'.");

        using var json = JsonDocument.Parse(result.Output);
        var properties = json.RootElement.GetProperty("Properties");
        string[] Read(string property) => properties.GetProperty(property).GetString()!
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        // A project that sets both only builds the first one.
        var single = Read("TargetFramework");
        var frameworks = single.Length > 0 ? single : Read("TargetFrameworks");
        if (requested is not null)
        {
            return frameworks.FirstOrDefault(framework => framework.Equals(requested, StringComparison.OrdinalIgnoreCase))
                ?? throw new CliException($"'{name}' doesn't target '{requested}'. Choose from: {string.Join(", ", frameworks)}.");
        }

        if (frameworks.Length > 1)
        {
            throw new CliException(
                $"'{name}' has more than one target framework. Choose one with --framework: {string.Join(", ", frameworks)}.");
        }

        return single.Length > 0 ? null : frameworks.FirstOrDefault();
    }

    /// <summary>What to pass to <c>dotnet</c> to build the project.</summary>
    /// <param name="framework">Leaves out the others, if the project has several.</param>
    public string[] GetBuildArguments(string? framework)
    {
        string[] arguments = ["build", FilePath, "-nologo", "-v", "quiet"];
        return framework is null ? arguments : [.. arguments, "--framework", framework];
    }

    /// <summary>Finds the folder that the app is built to.</summary>
    /// <param name="framework">Needed if the project lists its target frameworks.</param>
    /// <param name="cancellationToken">Stops MSBuild.</param>
    public async Task<string> GetOutputFolderAsync(string? framework, CancellationToken cancellationToken)
    {
        string[] arguments = ["msbuild", FilePath, "-getProperty:TargetPath"];
        var result = await DotNet.RunAsync(
            Directory,
            framework is null ? arguments : [.. arguments, $"-property:TargetFramework={framework}"],
            cancellationToken);
        result.ThrowIfFailed($"Could not read '{Path.GetFileName(FilePath)}'.");
        return Path.GetDirectoryName(result.Output.Trim())!;
    }

    /// <summary>
    /// Finds the namespace a class is declared in by searching the project's files.
    /// Returns null if there is no such class, or if several namespaces have one.
    /// </summary>
    public string? FindNamespace(string className)
    {
        var declaration = new Regex(
            $@"^[ \t]*(?:(?:public|internal|sealed|abstract|partial)\s+)*(?:class|record)\s+{Regex.Escape(className)}\b(?!\s*<)",
            RegexOptions.Multiline);

        var namespaces = new HashSet<string>();
        foreach (var file in EnumerateSourceFiles())
        {
            var source = File.ReadAllText(file);
            if (declaration.Match(source) is { Success: true } match
                && Regex.Matches(source[..match.Index], @"^[ \t]*namespace\s+([\w.@]+)", RegexOptions.Multiline) is [.., var last])
            {
                namespaces.Add(last.Groups[1].Value);
            }
        }

        return namespaces.Count == 1 ? namespaces.Single() : null;
    }

    public FileSystemEnumerable<string> EnumerateSourceFiles() => new(
        Directory,
        static (ref FileSystemEntry entry) => entry.ToFullPath(),
        new EnumerationOptions { RecurseSubdirectories = true })
    {
        ShouldIncludePredicate = static (ref FileSystemEntry entry) =>
            !entry.IsDirectory && entry.FileName.EndsWith(".cs", StringComparison.OrdinalIgnoreCase),
        ShouldRecursePredicate = static (ref FileSystemEntry entry) => entry.FileName is not ("bin" or "obj" or "node_modules"),
    };
}
