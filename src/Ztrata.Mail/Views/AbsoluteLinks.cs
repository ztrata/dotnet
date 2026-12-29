using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;

namespace Ztrata.Mail;

/// <summary>Adds the app's address to links and images, as an email has no address of its own.</summary>
internal static partial class AbsoluteLinks
{
    private static readonly string[] Attributes = ["href", "src", "background", "poster", "action"];

    public static void Apply(IDocument document, string mailable, Uri? baseUrl)
    {
        foreach (var element in document.All)
        {
            foreach (var name in Attributes)
            {
                Update(element, name, url => Resolve(url, $"<{element.LocalName} {name}>"));
            }

            Update(element, "srcset", value => ResolveSet(value, url => Resolve(url, $"<{element.LocalName} srcset>")));
            Update(element, "style", css => ResolveCss(css, $"the style of <{element.LocalName}>"));
            if (element is IHtmlStyleElement)
            {
                element.TextContent = ResolveCss(element.TextContent, "<style>");
            }
        }

        string ResolveCss(string css, string place) =>
            CssUrl().Replace(css, match => $"url({match.Groups["quote"]}{Resolve(match.Groups["url"].Value, place)}{match.Groups["quote"]})");

        string Resolve(string url, string place)
        {
            url = url.Trim();
            if (url.StartsWith('#') || Scheme().IsMatch(url))
            {
                return url;
            }

            if (baseUrl is null)
            {
                // Leaves out the link, as exceptions are often logged and it can be private.
                throw new InvalidOperationException(
                    $"{mailable} has a relative link in {place}, which wouldn't work in an email. "
                    + "Set Mail:BaseUrl in the app's configuration to the app's address, such as https://example.com.");
            }

            if (url.StartsWith("//", StringComparison.Ordinal))
            {
                return $"{baseUrl.Scheme}:{url}";
            }

            // Keeps the path of the base URL, for an app that isn't at the root of its domain. With "./", the rest can't be read as another address.
            var root = new Uri(baseUrl.AbsoluteUri.TrimEnd('/') + "/");
            return new Uri(root, "./" + url.TrimStart('/')).AbsoluteUri;
        }
    }

    private static void Update(IElement element, string name, Func<string, string> change)
    {
        if (element.GetAttribute(name) is { } value && change(value) is var changed && changed != value)
        {
            element.SetAttribute(name, changed);
        }
    }

    /// <summary>Changes the addresses in a list such as <c>a.png 1x, b.png 2x</c>.</summary>
    private static string ResolveSet(string value, Func<string, string> resolve)
    {
        var result = new StringBuilder();
        for (var position = 0; position < value.Length;)
        {
            if (char.IsWhiteSpace(value[position]) || value[position] == ',')
            {
                position++;
                continue;
            }

            var end = position;
            while (end < value.Length && !char.IsWhiteSpace(value[end]))
            {
                end++;
            }

            // An address can have commas in it, but not at its end.
            var url = value[position..end].TrimEnd(',');
            var next = end;
            if (url.Length == end - position)
            {
                next = value.IndexOf(',', end) is >= 0 and var comma ? comma : value.Length;
            }

            var size = value[end..next].Trim();
            result.Append(result.Length == 0 ? "" : ", ").Append(resolve(url)).Append(size.Length == 0 ? "" : " ").Append(size);
            position = next;
        }

        return result.ToString();
    }

    // Not Uri.TryCreate, which takes "/path" for a file on Linux.
    [GeneratedRegex(@"^[a-z][a-z0-9+.-]*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Scheme();

    [GeneratedRegex("""url\(\s*(?<quote>["']?)(?<url>[^"')]+)\k<quote>\s*\)""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CssUrl();
}
