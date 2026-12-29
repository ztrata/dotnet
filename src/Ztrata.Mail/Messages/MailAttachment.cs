namespace Ztrata.Mail;

/// <summary>A file that is sent with an email.</summary>
public sealed class MailAttachment
{
    /// <summary>The name of the file, such as <c>invoice.pdf</c>.</summary>
    public required string Name { get; init; }

    /// <summary>The type of the file, such as <c>application/pdf</c>.</summary>
    public required string ContentType { get; init; }

    public required byte[] Content { get; init; }
}
