namespace Ztrata.Mail;

/// <summary>A rendered email and the type of <see cref="Mailable"/> that produced it.</summary>
public sealed class RecordedMail
{
    internal RecordedMail(Type mailableType, MailMessage message) => (MailableType, Message) = (mailableType, message);

    public Type MailableType { get; }
    public MailMessage Message { get; }
    public MailAddress From => Message.From;
    public IReadOnlyList<MailAddress> To => Message.To;
    public IReadOnlyList<MailAddress> Cc => Message.Cc;
    public IReadOnlyList<MailAddress> Bcc => Message.Bcc;
    public IReadOnlyList<MailAddress> ReplyTo => Message.ReplyTo;
    public string Subject => Message.Subject;
    public string? Html => Message.Html;
    public string? Text => Message.Text;
    public IReadOnlyList<MailAttachment> Attachments => Message.Attachments;
}
