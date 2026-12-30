using Microsoft.AspNetCore.Components;
using MimeKit;
using MimeKit.Utils;

namespace Ztrata.Mail;

/// <summary>Writes an email, in the <c>Build</c> method of a <see cref="Mailable"/>.</summary>
public sealed class MailBuilder
{
    private readonly string _mailable;
    private readonly List<MailAddress> _to = [];
    private readonly List<MailAddress> _cc = [];
    private readonly List<MailAddress> _bcc = [];
    private readonly List<MailAddress> _replyTo = [];
    private readonly List<MailAttachment> _attachments = [];
    private MailAddress? _from;
    private string _subject = "";
    private string? _text;
    private string? _html;

    /// <param name="mailable">The name of the email, for errors.</param>
    internal MailBuilder(string mailable) => _mailable = mailable;

    /// <summary>The component that the HTML still has to be rendered from.</summary>
    internal Type? Component { get; private set; }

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

    /// <summary>Sets the content as plain text. With HTML as well, the reader's email app chooses which one to show.</summary>
    public MailBuilder Text(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _text = text;
        return this;
    }

    /// <summary>Sets the content as HTML. Values that you put in it are not escaped. With <see cref="View"/>, they are.</summary>
    public MailBuilder Html(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        (_html, Component) = (html, null);
        return this;
    }

    /// <summary>
    /// Sets the content as a Razor component, which needs a <c>[Parameter]</c> of the email's own type.
    /// Its CSS is moved inline, and the plain text is made from it unless <see cref="Text"/> sets that.
    /// </summary>
    public MailBuilder View<TComponent>()
        where TComponent : IComponent
    {
        (_html, Component) = (null, typeof(TComponent));
        return this;
    }

    /// <summary>Attaches a file.</summary>
    /// <param name="name">The name that the recipient sees, such as <c>invoice.pdf</c>.</param>
    /// <param name="content">What is in the file. Don't change it afterwards, as a queued email is sent later.</param>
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

    internal void ThrowIfIncomplete(MailAddress? defaultFrom) => GetSender(defaultFrom);

    internal void SetRendered((string Html, string Text) content)
    {
        (_html, Component) = (content.Html, null);
        _text ??= content.Text;
    }

    internal MailMessage ToMessage(MailAddress? defaultFrom)
    {
        var from = GetSender(defaultFrom);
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

    /// <summary>Gets the sender, and checks that there are a recipient and content too.</summary>
    private MailAddress GetSender(MailAddress? defaultFrom)
    {
        var from = _from ?? defaultFrom ?? throw new InvalidOperationException(
            $"{_mailable} has no sender. Set a default one with Mail:From:Email in the app's configuration, or call From() in the email.");
        if (_to.Count + _cc.Count + _bcc.Count == 0)
        {
            throw new InvalidOperationException($"{_mailable} has no recipient. Add one with To(), Cc() or Bcc().");
        }

        if (string.IsNullOrWhiteSpace(_text) && string.IsNullOrWhiteSpace(_html) && Component is null && _attachments.Count == 0)
        {
            throw new InvalidOperationException($"{_mailable} has no content. Add it with View(), Text() or Html().");
        }

        return from;
    }

    private MailBuilder Add(List<MailAddress> addresses, string email, string? name)
    {
        addresses.Add(new(email, name));
        return this;
    }
}
