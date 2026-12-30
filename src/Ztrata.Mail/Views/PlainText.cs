using System.Globalization;
using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;

namespace Ztrata.Mail;

/// <summary>Writes HTML as plain text, for email apps that don't show HTML, and for spam filters that expect both.</summary>
internal sealed class PlainText
{
    private readonly StringBuilder _text = new();
    private string _indent = "";

    /// <summary>What the next line starts with instead of the indent, such as the number of a list item.</summary>
    private string? _marker;

    private int _lineBreaks;
    private bool _hasSpace;

    private PlainText()
    {
    }

    public static string From(IElement body)
    {
        var writer = new PlainText();
        writer.WriteChildren(body);
        return writer._text.ToString();
    }

    private void WriteChildren(INode parent)
    {
        foreach (var node in parent.ChildNodes)
        {
            if (node is IText text)
            {
                WriteText(text.Data);
            }
            else if (node is IElement element && !IsHidden(element))
            {
                WriteElement(element);
            }
        }
    }

    private void WriteElement(IElement element)
    {
        switch (element.LocalName)
        {
            case "head" or "style" or "script" or "template" or "title" or "noscript":
                break;
            case "br":
                // Counted, so that two of them leave an empty line.
                _lineBreaks = Math.Min(2, _lineBreaks + 1);
                _hasSpace = false;
                break;
            case "hr":
                Break(2);
                Write("---");
                Break(2);
                break;
            case "img":
                WriteText(element.GetAttribute("alt") ?? "");
                break;
            case "a":
                WriteLink(element);
                break;
            case "pre":
                Break(2);
                WriteLines(element.TextContent);
                Break(2);
                break;
            case "ul" or "ol":
                WriteList(element);
                break;
            case "td" or "th":
                WriteChildren(element);
                _hasSpace = true;
                break;
            case "p" or "h1" or "h2" or "h3" or "h4" or "h5" or "h6" or "table" or "blockquote" or "dl" or "figure":
                Break(2);
                WriteChildren(element);
                Break(2);
                break;
            case "div" or "tr" or "li" or "dt" or "dd" or "section" or "article" or "header" or "footer" or "main" or "nav" or "aside"
                or "address" or "center" or "caption" or "figcaption" or "form" or "fieldset":
                Break(1);
                WriteChildren(element);
                Break(1);
                break;
            default:
                WriteChildren(element);
                break;
        }
    }

    private void WriteLink(IElement link)
    {
        var start = _text.Length;
        WriteChildren(link);
        var url = link.GetAttribute("href") ?? "";
        if (url.Length == 0 || url.StartsWith('#'))
        {
            return;
        }

        var text = _text.ToString(start, _text.Length - start).Trim();
        var isContact = url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) || url.StartsWith("tel:", StringComparison.OrdinalIgnoreCase);
        var address = isContact ? url[(url.IndexOf(':') + 1)..] : url;
        if (text.Length == 0)
        {
            Write(address);
        }
        else if (!text.EndsWith(address, StringComparison.OrdinalIgnoreCase)
            || (!isContact && !text.EndsWith(address[FindPath(address)..], StringComparison.Ordinal)))
        {
            _hasSpace = true;
            Write($"({address})");
        }
    }

    /// <summary>Finds what comes after the scheme and domain of an address, as only there the case matters.</summary>
    private static int FindPath(string address)
    {
        var domain = address.IndexOf("://", StringComparison.Ordinal);
        if (domain < 0)
        {
            return address.IndexOf(':') + 1;
        }

        var path = address.AsSpan(domain + 3).IndexOfAny('/', '?', '#');
        return path < 0 ? address.Length : domain + 3 + path;
    }

    private void WriteList(IElement list)
    {
        // A list in another one follows its item without an empty line.
        var distance = _indent.Length > 0 ? 1 : 2;
        Break(distance);
        var number = (list as IHtmlOrderedListElement)?.Start ?? 1;
        var outer = _indent;
        foreach (var item in list.Children.Where(static child => child.LocalName == "li" && !IsHidden(child)))
        {
            var marker = list.LocalName == "ol" ? $"{number++.ToString(CultureInfo.InvariantCulture)}. " : "- ";
            Break(1);
            (_marker, _indent) = (outer + marker, outer + new string(' ', marker.Length));
            WriteChildren(item);
            (_marker, _indent) = (null, outer);
        }

        Break(distance);
    }

    private void WriteLines(string text)
    {
        foreach (var line in text.ReplaceLineEndings("\n").Trim('\n').Split('\n'))
        {
            if (line.Trim().Length > 0)
            {
                Write(line.TrimEnd());
            }

            _lineBreaks++;
        }
    }

    private void WriteText(string text)
    {
        foreach (var (index, word) in text.Split([' ', '\t', '\r', '\n', '\f']).Index())
        {
            // The text had whitespace here, and any amount of it counts as one space.
            _hasSpace |= index > 0;
            if (word.Length > 0)
            {
                Write(word.Replace('\u00A0', ' '));
            }
        }
    }

    private void Break(int lines)
    {
        _lineBreaks = Math.Max(_lineBreaks, lines);
        _hasSpace = false;
    }

    /// <summary>Writes text, after the line breaks or space that came before it. These are left out at the end of the email.</summary>
    private void Write(string text)
    {
        if (_text.Length == 0 || _lineBreaks > 0)
        {
            _text.Append('\n', _text.Length == 0 ? 0 : _lineBreaks).Append(_marker ?? _indent);
            _marker = null;
        }
        else if (_hasSpace)
        {
            _text.Append(' ');
        }

        _text.Append(text);
        (_lineBreaks, _hasSpace) = (0, false);
    }

    /// <summary>Such as the text that some emails have only for the preview in the inbox.</summary>
    private static bool IsHidden(IElement element) =>
        element.HasAttribute("hidden")
        || (element.GetAttribute("style") is { } style
            && Css.ParseDeclarations(style).LastOrDefault(static declaration => declaration.Name == "display").Value is { } display
            && display.Equals("none", StringComparison.OrdinalIgnoreCase));
}
