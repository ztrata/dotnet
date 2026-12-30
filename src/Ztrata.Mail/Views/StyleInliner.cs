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
        var sheets = new List<(IHtmlStyleElement Element, List<(Css.Rule Rule, bool IsCopy)> Rules)>();
        var keepsImportant = false;

        foreach (var sheet in document.QuerySelectorAll("style").OfType<IHtmlStyleElement>().ToArray())
        {
            // The whole sheet is for some screens only.
            if (sheet.GetAttribute("media")?.Trim() is { Length: > 0 } media && !media.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                keepsImportant |= Important().IsMatch(sheet.TextContent);
                continue;
            }

            var kept = new List<(Css.Rule Rule, bool IsCopy)>();
            foreach (var rule in Css.ParseRules(sheet.TextContent))
            {
                // Rules inside of others can depend on anything, so those stay together.
                if (rule.Block is null || rule.Prelude.StartsWith('@') || rule.Block.Contains('{'))
                {
                    kept.Add((rule, IsCopy: false));
                    continue;
                }

                var declarations = Css.ParseDeclarations(rule.Block);
                var important = string.Join("; ", declarations.Where(static declaration => declaration.IsImportant)
                    .Select(static declaration => $"{declaration.Name}: {declaration.Value} !important"));
                var keptSelectors = new List<string>();
                foreach (var text in Css.Split(rule.Prelude, ','))
                {
                    if (!CanBeInline(text) || parser.ParseSelector(text) is not { } selector)
                    {
                        keptSelectors.Add(text);
                        continue;
                    }

                    order++;
                    var matches = targets.Where(element => selector.Match(element, document.DocumentElement)).ToArray();
                    if (matches.Length > 0 && important.Length > 0)
                    {
                        kept.Add((new(text, $" {important} "), IsCopy: true));
                    }

                    foreach (var element in matches)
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
                    kept.Add((rule with { Prelude = string.Join(", ", keptSelectors) }, IsCopy: false));
                }
            }

            sheets.Add((sheet, kept));

            // What an imported stylesheet has isn't known.
            keepsImportant |= kept.Any(static item => !item.IsCopy
                && (item.Rule.Block is { } block ? Important().IsMatch(block) : item.Rule.Prelude.StartsWith("@import", StringComparison.OrdinalIgnoreCase)));
        }

        foreach (var (sheet, rules) in sheets)
        {
            // An !important rule that stays would win from the inline style, even if the moved rule was !important too.
            // With a copy of the moved rule in its old place, the same one wins as before.
            var kept = rules.Where(item => !item.IsCopy || keepsImportant).Select(static item => item.Rule).ToArray();
            if (kept.Length == 0)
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

        // An earlier value can be the fallback for apps that don't know the last one, so only repeated values are left out.
        var last = new Dictionary<(string Name, string Value), Style>();
        foreach (var style in sorted)
        {
            last[(style.Declaration.Name, style.Declaration.Value)] = style;
        }

        var used = sorted.Where(style => ReferenceEquals(last[(style.Declaration.Name, style.Declaration.Value)], style));

        // Inline styles already win from others. Keeping !important would also make them win from media queries.
        return string.Join("; ", used.Select(static style =>
            $"{style.Declaration.Name}: {style.Declaration.Value}{(style is { IsOwn: true, Declaration.IsImportant: true } ? " !important" : "")}"));
    }

    /// <param name="Order">The place of the rule among all rules.</param>
    /// <param name="IsOwn">Whether it comes from the element's own <c>style</c> attribute.</param>
    private sealed record Style(Css.Declaration Declaration, Priority Specificity, int Order, bool IsOwn);

    [GeneratedRegex(@"!\s*important", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Important();

    [GeneratedRegex("""\\.|"[^"]*"|'[^']*'|\[[^\]]*\]""", RegexOptions.Singleline)]
    private static partial Regex NotPseudoClass();

    // With two colons, the name is empty, which isn't in the list.
    [GeneratedRegex(@":([a-z-]*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PseudoClass();
}
