using System.Text.RegularExpressions;
using AngleSharp.Css;
using AngleSharp.Css.Dom;
using AngleSharp.Css.Parser;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;

namespace Ztrata.Mail;

/// <summary>Moves CSS from <c>&lt;style&gt;</c> to the elements it is for. Rules that only work in a stylesheet stay there.</summary>
internal static partial class StyleInliner
{
    // The others depend on what the reader does, or on parts that aren't elements.
    private static readonly HashSet<string> InlinePseudoClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "root", "empty", "not", "is", "where", "has",
        "first-child", "last-child", "only-child", "nth-child", "nth-last-child",
        "first-of-type", "last-of-type", "only-of-type", "nth-of-type", "nth-last-of-type",
    };

    public static void Apply(IDocument document)
    {
        var parser = new CssSelectorParser();
        var styles = new Dictionary<IElement, List<Style>>();
        IElement[] targets = [document.DocumentElement, document.Body!, .. document.Body!.QuerySelectorAll("*")];
        var order = 0;

        foreach (var sheet in document.QuerySelectorAll("style").OfType<IHtmlStyleElement>().ToArray())
        {
            // The whole sheet is for some screens only.
            if (sheet.GetAttribute("media")?.Trim() is { Length: > 0 } media && !media.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var kept = new List<Css.Rule>();
            foreach (var rule in Css.ParseRules(sheet.TextContent))
            {
                // Rules inside of others can depend on anything, so those stay together.
                if (rule.Block is null || rule.Prelude.StartsWith('@') || rule.Block.Contains('{'))
                {
                    kept.Add(rule);
                    continue;
                }

                var declarations = Css.ParseDeclarations(rule.Block);
                var keptSelectors = new List<string>();
                foreach (var text in Css.Split(rule.Prelude, ','))
                {
                    if (!CanBeInline(text) || parser.ParseSelector(text) is not { } selector)
                    {
                        keptSelectors.Add(text);
                        continue;
                    }

                    order++;
                    foreach (var element in targets.Where(element => selector.Match(element, document.DocumentElement)))
                    {
                        if (!styles.TryGetValue(element, out var list))
                        {
                            styles[element] = list = [];
                        }

                        list.AddRange(declarations.Select(declaration => new Style(declaration, selector.Specificity, order, IsOwn: false)));
                    }
                }

                if (keptSelectors.Count > 0)
                {
                    kept.Add(rule with { Prelude = string.Join(", ", keptSelectors) });
                }
            }

            if (kept.Count == 0)
            {
                sheet.Remove();
            }
            else
            {
                sheet.TextContent = string.Join('\n', kept);
            }
        }

        foreach (var (element, list) in styles)
        {
            var own = Css.ParseDeclarations(element.GetAttribute("style") ?? "");
            list.AddRange(own.Select(static declaration => new Style(declaration, default, 0, IsOwn: true)));
            element.SetAttribute("style", Write(list));
        }
    }

    private static bool CanBeInline(string selector) =>
        PseudoClass().Matches(NotPseudoClass().Replace(selector, "")).All(static match => InlinePseudoClasses.Contains(match.Groups[1].Value));

    /// <summary>Writes the styles so that those that win come last.</summary>
    private static string Write(List<Style> styles)
    {
        // The sort is stable, so declarations of the same rule stay in order.
        var sorted = styles
            .OrderBy(static style => style.Declaration.IsImportant)
            .ThenBy(static style => style.IsOwn)
            .ThenBy(static style => style.Specificity)
            .ThenBy(static style => style.Order)
            .ToArray();

        // A rule can set a property twice, with a fallback for older apps, so only those that another rule replaces are left out.
        var last = new Dictionary<string, Style>(StringComparer.Ordinal);
        foreach (var style in sorted)
        {
            last[style.Declaration.Name] = style;
        }

        var used = sorted.Where(style => last[style.Declaration.Name] is var winner
            && (winner.Order, winner.IsOwn, winner.Declaration.IsImportant) == (style.Order, style.IsOwn, style.Declaration.IsImportant));

        // Inline styles already win from others. Keeping !important would also make them win from media queries.
        return string.Join("; ", used.Select(static style =>
            $"{style.Declaration.Name}: {style.Declaration.Value}{(style is { IsOwn: true, Declaration.IsImportant: true } ? " !important" : "")}"));
    }

    /// <param name="Order">The place of the rule among all rules.</param>
    /// <param name="IsOwn">Whether it comes from the element's own <c>style</c> attribute.</param>
    private sealed record Style(Css.Declaration Declaration, Priority Specificity, int Order, bool IsOwn);

    [GeneratedRegex("""\\.|"[^"]*"|'[^']*'|\[[^\]]*\]""", RegexOptions.Singleline)]
    private static partial Regex NotPseudoClass();

    // With two colons, the name is empty, which isn't in the list.
    [GeneratedRegex(@":([a-z-]*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PseudoClass();
}
