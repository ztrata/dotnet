using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Ztrata.Mail;

/// <summary>Turns the HTML of a component into HTML that email apps can show, and into plain text.</summary>
internal static class MailHtml
{
    /// <param name="mailable">The name of the email, for errors.</param>
    public static (string Html, string Text) Finish(string html, string mailable, Uri? baseUrl)
    {
        var document = new HtmlParser().ParseDocument(html);
        StyleInliner.Apply(document);
        AbsoluteLinks.Apply(document, mailable, baseUrl);

        // Without a doctype, email apps that show the HTML in a browser would imitate very old ones.
        var doctype = document.Doctype is null ? "<!DOCTYPE html>" : "";
        return (doctype + document.ToHtml(), PlainText.From(document.Body!));
    }
}
