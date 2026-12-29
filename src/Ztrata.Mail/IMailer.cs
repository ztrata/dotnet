namespace Ztrata.Mail;

/// <summary>Sends emails. Inject it anywhere, including in jobs.</summary>
public interface IMailer
{
    /// <summary>Sends an email, and waits until the mail server has accepted it. In development, it is saved as a file instead.</summary>
    /// <exception cref="InvalidOperationException">The email has no sender, recipient or content.</exception>
    /// <exception cref="MailRefusedException">The mail server refused the email.</exception>
    /// <exception cref="System.Security.Authentication.AuthenticationException">The mail server refused the username and password.</exception>
    Task SendAsync(Mailable mail, CancellationToken cancellationToken = default);
}
