namespace Ztrata.Generator.Pipelines;

/// <summary>Turns the path of a route file into the parts of a URL.</summary>
internal static class RoutePath
{
    private const string Folder = "Routes/";

    /// <summary>A quick check that rules out most files before the project folder is known.</summary>
    public static bool MayBeRoute(string filePath) => Normalize(filePath).Contains("/" + Folder);

    /// <summary>Gets the path relative to the project, or null if the file isn't in its <c>Routes</c> folder.</summary>
    public static string? GetRelative(string filePath, string projectDirectory)
    {
        var path = Normalize(filePath);
        var root = Normalize(projectDirectory).TrimEnd('/') + "/";
        if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var relative = path.Substring(root.Length);
        return relative.StartsWith(Folder, StringComparison.Ordinal) ? relative : null;
    }

    /// <summary>Splits a relative path such as <c>Routes/Users/[Id].cs</c> into its URL segments.</summary>
    public static IReadOnlyList<RouteSegment> Parse(string relativePath, out string? problem)
    {
        problem = null;
        var parts = relativePath.Substring(Folder.Length, relativePath.Length - Folder.Length - ".cs".Length).Split('/').ToList();
        if (string.Equals(parts[parts.Count - 1], "Index", StringComparison.OrdinalIgnoreCase))
        {
            parts.RemoveAt(parts.Count - 1);
        }

        var segments = new List<RouteSegment>();
        foreach (var part in parts)
        {
            if (part.StartsWith("[", StringComparison.Ordinal) && part.EndsWith("]", StringComparison.Ordinal))
            {
                var name = part.Substring(1, part.Length - 2);
                if (name.Length == 0 || char.IsDigit(name[0]) || !name.All(static c => char.IsLetterOrDigit(c) || c == '_'))
                {
                    problem = $"'{part}' is not a valid parameter name";
                }
                else if (segments.Any(segment => segment.Matches(name)))
                {
                    problem = $"'{part}' appears more than once";
                }

                segments.Add(new(name, IsParameter: true));
            }
            else
            {
                if (!part.All(static c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' or '~'))
                {
                    problem = $"'{part}' has characters that are not allowed; use letters, digits, '-', '_', '.' or '~', or wrap a parameter in [ ]";
                }

                segments.Add(new(part.ToLowerInvariant(), IsParameter: false));
            }
        }

        return segments;
    }

    private static string Normalize(string path) => path.Replace('\\', '/');
}

internal sealed record RouteSegment(string Text, bool IsParameter)
{
    /// <summary>The name to use in code and in the route pattern, such as <c>userId</c> for <c>[UserId]</c>.</summary>
    public string ParameterName => char.ToLowerInvariant(Text[0]) + Text.Substring(1);

    public bool Matches(string parameterName) =>
        IsParameter && string.Equals(Text, parameterName, StringComparison.OrdinalIgnoreCase);
}
