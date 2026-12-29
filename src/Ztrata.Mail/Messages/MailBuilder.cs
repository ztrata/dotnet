using MimeKit;
using MimeKit.Utils;

namespace Ztrata.Mail;

/// <summary>Writes an email, in the <c>Build</c> method of a <see cref="Mailable"/>.</summary>
public sealed class MailBuilder
{
    private readonly List<MailAddress> _to = [];
    private readonly List<MailAddress> _cc = [];
    private readonly List<MailAddress> _bcc = [];
    private readonly List<MailAddress> _replyTo = [];
    private readonly List<MailAttachment> _attachments = [];
    private MailAddress? _from;
    private string _subject = "";
    private string? _text;
    private string? _html;

    internal MailBuilder()
    {
    }

    /// <summary>Sends the email from another address than the default one in the options.</summary>
    public MailBuilder From(string email, string? name = null)
    {
        _from = new(email, name);
        return this;
    }

    /// <summary>Adds a recipient. Call it again to add more, who can all see each other.</summary>
    public MailBuilder To(string email, string? name = null) => Add(_to, email, name);

    /// <summary>Adds someone who gets a copy, which the other recipients can see.</summary>
    public MailBuilder Cc(string email, string? name = null) => Add(_cc, email, name);

    /// <summary>Adds someone who gets a copy, without the other recipients knowing.</summary>
    public MailBuilder Bcc(string email, string? name = null) => Add(_bcc, email, name);

    /// <summary>Adds an address that replies go to, instead of the sender.</summary>
    public MailBuilder ReplyTo(string email, string? name = null) => Add(_replyTo, email, name);

    public MailBuilder Subject(string subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        _subject = HeaderText.Clean(subject);
        return this;
    }

    /// <summary>Sets the content as plain text. With <see cref="Html"/> as well, the reader's email app chooses which one to show.</summary>
    public MailBuilder Text(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _text = text;
        return this;
    }

    /// <summary>Sets the content as HTML. Values that you put in it are not escaped, so use <c>HtmlEncoder</c> for those.</summary>
    public MailBuilder Html(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        _html = html;
        return this;
    }

    /// <summary>Attaches a file.</summary>
    /// <param name="name">The name that the recipient sees, such as <c>invoice.pdf</c>.</param>
    /// <param name="content">What is in the file.</param>
    /// <param name="contentType">The type of the file, such as <c>application/pdf</c>. Taken from the name if left out.</param>
    public MailBuilder Attach(string name, byte[] content, string? contentType = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(content);
        contentType ??= MimeTypes.GetMimeType(name);
        if (!ContentType.TryParse(contentType, out _))
        {
            throw new ArgumentException($"'{contentType}' is not a content type. Use one such as application/pdf.", nameof(contentType));
        }

        _attachments.Add(new() { Name = HeaderText.Clean(name), ContentType = contentType, Content = content });
        return this;
    }

    internal MailMessage ToMessage(string mailable, MailAddress? defaultFrom)
    {
        var from = _from ?? defaultFrom ?? throw new InvalidOperationException(
            $"{mailable} has no sender. Set a default one with Mail:From:Email in the app's configuration, or call From() in the email.");
        if (_to.Count + _cc.Count + _bcc.Count == 0)
        {
            throw new InvalidOperationException($"{mailable} has no recipient. Add one with To(), Cc() or Bcc().");
        }

        if (string.IsNullOrWhiteSpace(_text) && string.IsNullOrWhiteSpace(_html) && _attachments.Count == 0)
        {
            throw new InvalidOperationException($"{mailable} has no content. Add it with Text() or Html().");
        }

        return new()
        {
            // By default, MimeKit would put the server's own name in it.
            Id = MimeUtils.GenerateMessageId(from.Email[(from.Email.LastIndexOf('@') + 1)..]),
            Date = DateTimeOffset.UtcNow,
            From = from,
            To = _to,
            Cc = _cc,
            Bcc = _bcc,
            ReplyTo = _replyTo,
            Subject = _subject,
            Text = _text,
            Html = _html,
            Attachments = _attachments,
        };
    }

    private MailBuilder Add(List<MailAddress> addresses, string email, string? name)
    {
        addresses.Add(new(email, name));
        return this;
    }
}
