using Ztrata.Generator.Pipelines;

namespace Ztrata.Cli.Scaffolding;

internal static class RouteFile
{
    private const string Folder = "Routes";
    private static readonly string[] Verbs = ["Get", "Post", "Put", "Patch", "Delete"];

    public static SourceFile Create(string name, IEnumerable<string> methods)
    {
        var verbs = GetVerbs(methods);
        var parts = SourceFile.Split(Folder, name);
        var path = $"{Folder}/{string.Join('/', parts)}.cs";
        var segments = RoutePath.Parse(path, out var problem);
        if (problem is not null)
        {
            throw new CliException($"'{name}' cannot be turned into a URL because {problem}.");
        }

        var parameters = segments.Where(static segment => segment.IsParameter).ToArray();
        var arguments = string.Join(", ", parameters.Select(static segment => $"{GetType(segment)} {Identifier.Escape(segment.ParameterName)}"));
        var handlers = verbs.Select(verb =>
            $"    public static IResult {verb}({arguments}) => TypedResults.{(verb == "Delete" ? "NoContent" : "Ok")}();");
        var url = "/" + string.Join('/', segments.Select(static segment => segment.IsParameter ? $"{{{segment.ParameterName}}}" : segment.Text));

        return new(
            path,
            rootNamespace =>
                $$"""
                namespace {{string.Join('.', [rootNamespace, Folder, .. parts[..^1].Select(GetName)])}};

                public static class {{GetClassName(parts)}}
                {
                {{string.Join("\n\n", handlers)}}
                }
                """,
            $" ({string.Join(", ", verbs.Select(static verb => verb.ToUpperInvariant()))} {url})");
    }

    /// <summary>Sorts the methods, and removes duplicates.</summary>
    private static string[] GetVerbs(IEnumerable<string> methods)
    {
        var names = methods
            .SelectMany(static value => value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (names.FirstOrDefault(static name => !Verbs.Contains(name, StringComparer.OrdinalIgnoreCase)) is { } unknown)
        {
            throw new CliException($"'{unknown}' is not a supported method. Use get, post, put, patch or delete.");
        }

        return names.Count == 0
            ? throw new CliException("--methods needs at least one method, such as get.")
            : [.. Verbs.Where(names.Contains)];
    }

    /// <summary>
    /// Names the class after its file. The folder is a namespace, so the class can't be called just <c>Users</c>:
    /// that would clash with the files in <c>Routes/Users/</c>.
    /// </summary>
    private static string GetClassName(string[] parts)
    {
        var file = parts[^1];
        var parent = parts.Length > 1 ? GetName(parts[^2]) : "Home";
        if (file.Equals("Index", StringComparison.OrdinalIgnoreCase))
        {
            return parent + "Index";
        }

        return IsParameter(file) ? parent + GetName(file) : GetName(file) + "Route";
    }

    private static string GetName(string part) =>
        IsParameter(part) ? "By" + Identifier.ToPascalCase(part[1..^1]) : Identifier.ToPascalCase(part);

    private static bool IsParameter(string part) => part.StartsWith('[');

    private static string GetType(RouteSegment segment) =>
        segment.Matches("id") || segment.Text.EndsWith("Id", StringComparison.Ordinal) ? "int" : "string";
}
