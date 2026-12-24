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
}
