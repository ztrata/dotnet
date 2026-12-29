using System.Text;

namespace Ztrata.Mail;

/// <summary>
/// Splits CSS into its parts, and leaves their text as it is. A full parser would drop what it doesn't know,
/// such as the properties that only Outlook has.
/// </summary>
internal static class Css
{
    /// <param name="Prelude">What comes before the block, such as a selector or <c>@media print</c>.</param>
    /// <param name="Block">What is between the braces. Null if there are none, as in <c>@import</c>.</param>
    public readonly record struct Rule(string Prelude, string? Block)
    {
        public override string ToString() => Block is null ? $"{Prelude};" : $"{Prelude} {{{Block}}}";
    }

    /// <param name="Name">The property, in lower case.</param>
    public readonly record struct Declaration(string Name, string Value, bool IsImportant);

    public static List<Rule> ParseRules(string css)
    {
        css = RemoveComments(css);
        var rules = new List<Rule>();
        var start = 0;
        while (start < css.Length)
        {
            var end = Find(css, start, ";{");
            var prelude = css[start..end].Trim();
            if (end < css.Length && css[end] == '{')
            {
                var close = Find(css, end + 1, "}");
                rules.Add(new(prelude, css[(end + 1)..close]));
                end = close;
            }
            else if (prelude.StartsWith('@'))
            {
                rules.Add(new(prelude, null));
            }

            start = end + 1;
        }

        return rules;
    }

    public static List<Declaration> ParseDeclarations(string block)
    {
        const string important = "!important";
        var declarations = new List<Declaration>();
        foreach (var part in Split(RemoveComments(block), ';'))
        {
            var colon = part.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            var name = part[..colon].Trim();
            var value = part[(colon + 1)..].Trim();
            var mark = value.LastIndexOf('!');
            var isImportant = mark >= 0
                && string.Concat(value[mark..].Where(static c => !char.IsWhiteSpace(c))).Equals(important, StringComparison.OrdinalIgnoreCase);
            if (isImportant)
            {
                value = value[..mark].TrimEnd();
            }

            if (name.Length > 0 && value.Length > 0)
            {
                // The names of custom properties are the only ones where the case matters.
                declarations.Add(new(name.StartsWith("--", StringComparison.Ordinal) ? name : name.ToLowerInvariant(), value, isImportant));
            }
        }

        return declarations;
    }

    /// <summary>Splits text where the separator isn't in a string, or between brackets.</summary>
    public static List<string> Split(string css, char separator)
    {
        var parts = new List<string>();
        for (var start = 0; start <= css.Length;)
        {
            var end = Find(css, start, separator.ToString());
            if (css[start..end].Trim() is { Length: > 0 } part)
            {
                parts.Add(part);
            }

            start = end + 1;
        }

        return parts;
    }

    /// <summary>Finds the first of some characters that isn't in a string, or between brackets. Returns the length if there is none.</summary>
    private static int Find(string css, int start, string characters)
    {
        var depth = 0;
        for (var i = start; i < css.Length; i++)
        {
            if (depth == 0 && characters.Contains(css[i]))
            {
                return i;
            }

            switch (css[i])
            {
                case '\\':
                    i++;
                    break;
                case '"' or '\'':
                    i = FindEndOfString(css, i);
                    break;
                case '(' or '[' or '{':
                    depth++;
                    break;
                case ')' or ']' or '}':
                    depth = Math.Max(0, depth - 1);
                    break;
            }
        }

        return css.Length;
    }

    private static int FindEndOfString(string css, int start)
    {
        var i = start + 1;
        while (i < css.Length && css[i] != css[start])
        {
            i += css[i] == '\\' ? 2 : 1;
        }

        return Math.Min(i, css.Length - 1);
    }

    private static string RemoveComments(string css)
    {
        if (!css.Contains("/*", StringComparison.Ordinal))
        {
            return css;
        }

        var result = new StringBuilder(css.Length);
        for (var i = 0; i < css.Length; i++)
        {
            if (css[i] is '"' or '\'')
            {
                var end = FindEndOfString(css, i);
                result.Append(css, i, end - i + 1);
                i = end;
            }
            else if (css[i] == '/' && i + 1 < css.Length && css[i + 1] == '*')
            {
                var end = css.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = end < 0 ? css.Length : end + 1;
                result.Append(' ');
            }
            else
            {
                result.Append(css[i]);
            }
        }

        return result.ToString();
    }
}
