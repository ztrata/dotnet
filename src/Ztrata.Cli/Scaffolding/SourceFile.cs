namespace Ztrata.Cli.Scaffolding;

/// <param name="Path">The path relative to the project.</param>
/// <param name="GetContent">Creates the content from the project's root namespace.</param>
/// <param name="Note">Text to show after the path once the file is created.</param>
internal sealed record SourceFile(string Path, Func<string, string> GetContent, string Note = "")
{
    /// <summary>Splits what the user typed into folders and a file name, without the parts that are the same for every file.</summary>
    public static string[] Split(string folder, string name)
    {
        var path = name.Replace('\\', '/').TrimStart('/');
        if (path.StartsWith(folder + "/", StringComparison.Ordinal))
        {
            path = path[(folder.Length + 1)..];
        }

        if (path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            path = path[..^3];
        }

        // Names of only dots would leave the folder, and Windows drops a dot at the end of a name.
        var parts = path.Split('/');
        return parts.Any(static part => part.Length == 0 || part.EndsWith('.'))
            ? throw new CliException($"'{name}' is not a valid name.")
            : parts;
    }
}
