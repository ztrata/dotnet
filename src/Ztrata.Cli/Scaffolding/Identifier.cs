namespace Ztrata.Cli.Scaffolding;

/// <summary>Turns text into names that C# accepts.</summary>
internal static class Identifier
{
    private static readonly HashSet<string> Keywords =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const",
        "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern",
        "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface",
        "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out", "override",
        "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof",
        "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "uint",
        "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
    ];

    public static bool IsValid(string name) =>
        name.Length > 0
        && (char.IsLetter(name[0]) || name[0] == '_')
        && name.All(static c => char.IsLetterOrDigit(c) || c == '_');

    public static string Escape(string name) => Keywords.Contains(name) ? "@" + name : name;

    /// <summary>Turns <c>blog-posts</c> into <c>BlogPosts</c>.</summary>
    public static string ToPascalCase(string text)
    {
        var words = text.Split(['-', '_', '.', '~'], StringSplitOptions.RemoveEmptyEntries);
        var name = string.Concat(words.Select(static word => char.ToUpperInvariant(word[0]) + word[1..]));
        return IsValid(name) ? name : "_" + name;
    }

    /// <summary>Turns <c>my-app</c> into <c>my_app</c>, as <c>dotnet new</c> does.</summary>
    public static string ToNamespace(string text) => string.Join('.', text.Split('.').Select(static part =>
    {
        var name = string.Concat(part.Select(static c => char.IsLetterOrDigit(c) ? c : '_'));
        return Escape(IsValid(name) ? name : "_" + name);
    }));
}
