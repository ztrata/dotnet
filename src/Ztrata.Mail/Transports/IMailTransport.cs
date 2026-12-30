namespace Ztrata.Mail;

/// <summary>
/// Sends finished emails, such as through a provider's API. Register one as a singleton to use it instead of SMTP.
/// It isn't used in development, unless <see cref="MailOptions.SendInDevelopment"/> is on.
/// </summary>
public interface IMailTransport
{
    /// <summary>
    /// Sends the email, and throws if it wasn't accepted. Don't log addresses, the subject or the content,
    /// or put them in the message of an exception. Queued emails are tried again, unless it throws a
    /// <see cref="MailRefusedException"/> that is permanent.
    /// </summary>
    Task SendAsync(MailMessage message, CancellationToken cancellationToken);
}
