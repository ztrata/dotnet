namespace Ztrata.Mail;

/// <summary>A finished email, for an <see cref="IMailTransport"/> to send. All of it can be private, so don't log it.</summary>
public sealed class MailMessage
{
    /// <summary>The <c>Message-ID</c>, without the angle brackets.</summary>
    public required string Id { get; init; }

    public required DateTimeOffset Date { get; init; }

    public required MailAddress From { get; init; }

    public IReadOnlyList<MailAddress> To { get; init; } = [];

    public IReadOnlyList<MailAddress> Cc { get; init; } = [];

    /// <summary>Recipients that the others must not see.</summary>
    public IReadOnlyList<MailAddress> Bcc { get; init; } = [];

    public IReadOnlyList<MailAddress> ReplyTo { get; init; } = [];

    public string Subject { get; init; } = "";

    /// <summary>The content as plain text. An email has text, HTML, attachments, or several of these.</summary>
    public string? Text { get; init; }

    /// <summary>The content as HTML.</summary>
    public string? Html { get; init; }

    public IReadOnlyList<MailAttachment> Attachments { get; init; } = [];
}
