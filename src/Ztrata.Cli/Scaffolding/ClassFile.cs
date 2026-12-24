namespace Ztrata.Cli.Scaffolding;

/// <summary>A file that is named after the class in it.</summary>
internal static class ClassFile
{
    public static SourceFile Create(string folder, string name, Func<string, string, string> getContent)
    {
        // Starting with a capital also rules out C# keywords.
        string[] parts = [folder, .. SourceFile.Split(folder, name).Select(static part => char.ToUpperInvariant(part[0]) + part[1..])];
        if (parts.FirstOrDefault(static part => !Identifier.IsValid(part)) is { } invalid)
        {
            throw new CliException($"'{invalid}' is not a valid class name. Start with a letter, and use only letters, digits and '_'.");
        }

        return new(
            string.Join('/', parts) + ".cs",
            rootNamespace => getContent(string.Join('.', [rootNamespace, .. parts[..^1]]), parts[^1]));
    }
}
