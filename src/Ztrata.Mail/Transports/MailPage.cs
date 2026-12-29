using System.Net;
using System.Text;

namespace Ztrata.Mail;

/// <summary>Shows an email as a single HTML page, with its attachments in it.</summary>
internal static class MailPage
{
    public static string Render(MailMessage message)
    {
        var page = new StringBuilder(
            $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{{Encode(message.Subject)}}</title>
            <style>
            body { margin: 0; min-height: 100vh; display: flex; flex-direction: column; font: 15px/1.5 system-ui, sans-serif; color: #222; background: #f4f4f5; }
            header, h2, pre { padding: 0 24px; }
            h1 { font-size: 20px; }
            h2 { font-size: 14px; color: #666; }
            dl { display: grid; grid-template-columns: max-content 1fr; gap: 4px 16px; }
            dt { color: #666; }
            dd { margin: 0; overflow-wrap: anywhere; }
            iframe { flex: 1 0 60vh; border: 0; background: #fff; }
            pre { margin: 0; padding-block: 16px; background: #fff; white-space: pre-wrap; overflow-wrap: anywhere; }
            </style>
            </head>
            <body>
            <header>
            <h1>{{Encode(message.Subject)}}</h1>
            <dl>

            """);

        AddRow("From", [message.From]);
        AddRow("To", message.To);
        AddRow("CC", message.Cc);
        AddRow("BCC", message.Bcc);
        AddRow("Reply to", message.ReplyTo);
        if (message.Attachments.Count > 0)
        {
            var links = message.Attachments.Select(static file =>
                $"<a download=\"{Encode(file.Name)}\" href=\"data:{Encode(file.ContentType)};base64,{Convert.ToBase64String(file.Content)}\">{Encode(file.Name)}</a>");
            page.Append($"<dt>Attachments</dt><dd>{string.Join(", ", links)}</dd>\n");
        }

        page.Append("</dl>\n</header>\n");
        if (message.Html is not null)
        {
            // The sandbox stops scripts, as email apps do. Links open in a new tab, as many sites can't be shown in a frame.
            page.Append("<h2>HTML</h2>\n<iframe title=\"HTML\" sandbox=\"allow-popups allow-popups-to-escape-sandbox\" srcdoc=\"")
                .Append(Encode("<base target=\"_blank\">" + message.Html))
                .Append("\"></iframe>\n");
        }

        if (message.Text is not null)
        {
            // HTML drops a line break right after <pre>, so this one keeps the text's own.
            page.Append("<h2>Text</h2>\n<pre>\n").Append(Encode(message.Text)).Append("</pre>\n");
        }

        return page.Append("</body>\n</html>\n").ToString();

        void AddRow(string label, IReadOnlyList<MailAddress> addresses)
        {
            if (addresses.Count > 0)
            {
                var list = addresses.Select(static address => address.Name is null ? address.Email : $"{address.Name} <{address.Email}>");
                page.Append($"<dt>{label}</dt><dd>{Encode(string.Join(", ", list))}</dd>\n");
            }
        }
    }

    private static string Encode(string text) => WebUtility.HtmlEncode(text);
}
